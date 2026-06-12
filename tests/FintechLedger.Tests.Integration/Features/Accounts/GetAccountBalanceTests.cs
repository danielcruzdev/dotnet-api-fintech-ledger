using System.Net;
using System.Net.Http.Json;
using FintechLedger.Api.Database;
using FintechLedger.Api.Features.Accounts.GetAccountBalance;
using FintechLedger.Domain.Entities;
using FintechLedger.Domain.Enums;
using FintechLedger.Tests.Integration.Fixtures;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace FintechLedger.Tests.Integration.Features.Accounts;

public sealed class GetAccountBalanceTests(IntegrationTestFixture fixture)
    : IntegrationTest(fixture)
{
    [Fact]
    public async Task GetAccountBalance_WhenExists_Returns200WithBalanceInCents()
    {
        Balance balance = await SeedAccountWithBalanceAsync(
            available: 15000,
            onHold: 2500,
            totalDebits: 4000,
            totalCredits: 19000);

        HttpResponseMessage response =
            await Client.GetAsync($"/api/v1/accounts/{balance.AccountId}/balance");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        GetAccountBalanceResponse? content =
            await response.Content.ReadFromJsonAsync<GetAccountBalanceResponse>();

        content.Should().NotBeNull();
        content!.AccountId.Should().Be(balance.AccountId);
        content.Currency.Should().Be(balance.Currency);
        content.Available.Should().Be(15000);
        content.OnHold.Should().Be(2500);
        content.TotalDebits.Should().Be(4000);
        content.TotalCredits.Should().Be(19000);
        content.UpdatedAt.Should().BeCloseTo(balance.UpdatedAt, TimeSpan.FromMilliseconds(1));
    }

    [Fact]
    public async Task GetAccountBalance_ForNewAccount_ReturnsZeroBalance()
    {
        Balance balance = await SeedAccountWithBalanceAsync();

        HttpResponseMessage response =
            await Client.GetAsync($"/api/v1/accounts/{balance.AccountId}/balance");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        GetAccountBalanceResponse? content =
            await response.Content.ReadFromJsonAsync<GetAccountBalanceResponse>();

        content.Should().NotBeNull();
        content!.Available.Should().Be(0);
        content.OnHold.Should().Be(0);
        content.TotalDebits.Should().Be(0);
        content.TotalCredits.Should().Be(0);
    }

    [Fact]
    public async Task GetAccountBalance_WhenAccountDoesNotExist_Returns404()
    {
        Guid accountId = Guid.NewGuid();

        HttpResponseMessage response =
            await Client.GetAsync($"/api/v1/accounts/{accountId}/balance");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        string content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("Accounts.NotFound");
    }

    [Fact]
    public async Task GetAccountBalance_WhenIdIsInvalid_Returns400()
    {
        HttpResponseMessage response =
            await Client.GetAsync("/api/v1/accounts/not-a-guid/balance");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private async Task<Balance> SeedAccountWithBalanceAsync(
        decimal available = 0,
        decimal onHold = 0,
        decimal totalDebits = 0,
        decimal totalCredits = 0)
    {
        DateTime timestamp = DateTime.UtcNow;
        Account account = new()
        {
            Id = Guid.NewGuid(),
            ExternalId = $"balance-test:{Guid.NewGuid()}",
            Name = "Balance Test Account",
            Type = AccountType.Liability,
            Currency = "BRL",
            Status = AccountStatus.Active,
            CreatedAt = timestamp,
            UpdatedAt = timestamp
        };

        Balance balance = new()
        {
            AccountId = account.Id,
            Currency = account.Currency,
            Available = available,
            OnHold = onHold,
            TotalDebits = totalDebits,
            TotalCredits = totalCredits,
            Version = 1,
            UpdatedAt = timestamp
        };

        await using AsyncServiceScope scope = CreateScope();
        FintechLedgerDbContext dbContext =
            scope.ServiceProvider.GetRequiredService<FintechLedgerDbContext>();

        dbContext.Accounts.Add(account);
        dbContext.Balances.Add(balance);
        await dbContext.SaveChangesAsync();

        return balance;
    }
}
