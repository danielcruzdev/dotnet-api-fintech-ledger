using System.Net;
using System.Net.Http.Json;
using FintechLedger.Api.Database;
using FintechLedger.Api.Features.Accounts.UpdateAccountStatus;
using FintechLedger.Domain.Entities;
using FintechLedger.Domain.Enums;
using FintechLedger.Tests.Integration.Fixtures;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FintechLedger.Tests.Integration.Features.Accounts;

public sealed class UpdateAccountStatusTests(IntegrationTestFixture fixture)
    : IntegrationTest(fixture)
{
    [Theory]
    [InlineData(AccountStatus.Active, AccountStatus.Frozen)]
    [InlineData(AccountStatus.Active, AccountStatus.Closed)]
    [InlineData(AccountStatus.Frozen, AccountStatus.Active)]
    [InlineData(AccountStatus.Frozen, AccountStatus.Closed)]
    public async Task UpdateAccountStatus_WithValidTransition_Returns200(
        AccountStatus currentStatus,
        AccountStatus newStatus)
    {
        Account account = await SeedAccountAsync(currentStatus);

        HttpResponseMessage response = await PatchStatusAsync(account.Id, newStatus.ToString());

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        UpdateAccountStatusResponse? content =
            await response.Content.ReadFromJsonAsync<UpdateAccountStatusResponse>();

        content.Should().NotBeNull();
        content!.Id.Should().Be(account.Id);
        content.Status.Should().Be(newStatus);
        content.UpdatedAt.Should().BeAfter(account.UpdatedAt);

        Account persistedAccount = await GetAccountAsync(account.Id);
        persistedAccount.Status.Should().Be(newStatus);
        persistedAccount.UpdatedAt.Should().BeAfter(account.UpdatedAt);
    }

    [Theory]
    [InlineData(AccountStatus.Active, AccountStatus.Active)]
    [InlineData(AccountStatus.Frozen, AccountStatus.Frozen)]
    [InlineData(AccountStatus.Closed, AccountStatus.Active)]
    [InlineData(AccountStatus.Closed, AccountStatus.Frozen)]
    [InlineData(AccountStatus.Closed, AccountStatus.Closed)]
    public async Task UpdateAccountStatus_WithInvalidTransition_Returns422(
        AccountStatus currentStatus,
        AccountStatus newStatus)
    {
        Account account = await SeedAccountAsync(currentStatus);

        HttpResponseMessage response = await PatchStatusAsync(account.Id, newStatus.ToString());

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        string content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("Accounts.InvalidStatusTransition");

        Account persistedAccount = await GetAccountAsync(account.Id);
        persistedAccount.Status.Should().Be(currentStatus);
        persistedAccount.UpdatedAt.Should().BeCloseTo(
            account.UpdatedAt,
            TimeSpan.FromMilliseconds(1));
    }

    [Theory]
    [InlineData(1000, 0)]
    [InlineData(0, 1000)]
    public async Task UpdateAccountStatus_CloseWithBalance_Returns422(
        decimal available,
        decimal onHold)
    {
        Account account = await SeedAccountAsync(
            AccountStatus.Active,
            available,
            onHold);

        HttpResponseMessage response = await PatchStatusAsync(account.Id, "CLOSED");

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        string content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("Accounts.NonZeroBalance");

        Account persistedAccount = await GetAccountAsync(account.Id);
        persistedAccount.Status.Should().Be(AccountStatus.Active);
    }

    [Fact]
    public async Task UpdateAccountStatus_WhenAccountDoesNotExist_Returns404()
    {
        Guid accountId = Guid.NewGuid();

        HttpResponseMessage response = await PatchStatusAsync(accountId, "FROZEN");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        string content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("Accounts.NotFound");
    }

    [Theory]
    [InlineData("/api/v1/accounts/not-a-guid/status", "FROZEN")]
    [InlineData("/api/v1/accounts/00000000-0000-0000-0000-000000000001/status", "UNKNOWN")]
    [InlineData("/api/v1/accounts/00000000-0000-0000-0000-000000000001/status", "0")]
    public async Task UpdateAccountStatus_WithInvalidRequest_Returns400(
        string uri,
        string status)
    {
        HttpResponseMessage response = await Client.PatchAsJsonAsync(uri, new { status });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private Task<HttpResponseMessage> PatchStatusAsync(Guid accountId, string status) =>
        Client.PatchAsJsonAsync(
            $"/api/v1/accounts/{accountId}/status",
            new { status = status.ToUpperInvariant() });

    private async Task<Account> SeedAccountAsync(
        AccountStatus status,
        decimal available = 0,
        decimal onHold = 0)
    {
        DateTime timestamp = DateTime.UtcNow.AddMinutes(-1);
        Account account = new()
        {
            Id = Guid.NewGuid(),
            ExternalId = $"status-test:{Guid.NewGuid()}",
            Name = "Status Test Account",
            Type = AccountType.Liability,
            Currency = "BRL",
            Status = status,
            CreatedAt = timestamp,
            UpdatedAt = timestamp
        };

        Balance balance = new()
        {
            AccountId = account.Id,
            Currency = account.Currency,
            Available = available,
            OnHold = onHold,
            UpdatedAt = timestamp
        };

        await using AsyncServiceScope scope = CreateScope();
        FintechLedgerDbContext dbContext =
            scope.ServiceProvider.GetRequiredService<FintechLedgerDbContext>();

        dbContext.Accounts.Add(account);
        dbContext.Balances.Add(balance);
        await dbContext.SaveChangesAsync();

        return account;
    }

    private async Task<Account> GetAccountAsync(Guid accountId)
    {
        await using AsyncServiceScope scope = CreateScope();
        FintechLedgerDbContext dbContext =
            scope.ServiceProvider.GetRequiredService<FintechLedgerDbContext>();

        return await dbContext.Accounts
            .AsNoTracking()
            .SingleAsync(account => account.Id == accountId);
    }
}
