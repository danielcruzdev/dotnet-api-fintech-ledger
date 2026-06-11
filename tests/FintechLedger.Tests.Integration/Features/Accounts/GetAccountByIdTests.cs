using System.Net;
using System.Net.Http.Json;
using FintechLedger.Api.Database;
using FintechLedger.Api.Features.Accounts.GetAccountById;
using FintechLedger.Domain.Entities;
using FintechLedger.Domain.Enums;
using FintechLedger.Tests.Integration.Fixtures;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace FintechLedger.Tests.Integration.Features.Accounts;

public sealed class GetAccountByIdTests(IntegrationTestFixture fixture)
    : IntegrationTest(fixture)
{
    [Fact]
    public async Task GetAccountById_WhenExists_Returns200WithCompleteAccount()
    {
        Account account = await SeedAccountAsync();

        HttpResponseMessage response =
            await Client.GetAsync($"/api/v1/accounts/{account.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        GetAccountByIdResponse? content =
            await response.Content.ReadFromJsonAsync<GetAccountByIdResponse>();

        content.Should().NotBeNull();
        content!.Id.Should().Be(account.Id);
        content.Name.Should().Be(account.Name);
        content.Type.Should().Be(account.Type);
        content.Currency.Should().Be(account.Currency);
        content.Status.Should().Be(account.Status);
        content.Metadata.Should().ContainKey("customerTier");
        content.CreatedAt.Should().BeCloseTo(account.CreatedAt, TimeSpan.FromMilliseconds(1));
        content.UpdatedAt.Should().BeCloseTo(account.UpdatedAt, TimeSpan.FromMilliseconds(1));
    }

    [Fact]
    public async Task GetAccountById_WhenNotExists_Returns404()
    {
        Guid accountId = Guid.NewGuid();

        HttpResponseMessage response = await Client.GetAsync($"/api/v1/accounts/{accountId}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        string content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("Accounts.NotFound");
    }

    [Fact]
    public async Task GetAccountById_WhenIdIsInvalid_Returns400()
    {
        HttpResponseMessage response = await Client.GetAsync("/api/v1/accounts/not-a-guid");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private async Task<Account> SeedAccountAsync()
    {
        DateTime timestamp = DateTime.UtcNow;
        Account account = new()
        {
            Id = Guid.NewGuid(),
            ExternalId = $"customer:{Guid.NewGuid()}",
            Name = "Statement Wallet",
            Type = AccountType.Liability,
            Currency = "BRL",
            Status = AccountStatus.Active,
            Metadata = new Dictionary<string, object>
            {
                ["customerTier"] = "premium"
            },
            CreatedAt = timestamp,
            UpdatedAt = timestamp
        };

        Balance balance = new()
        {
            AccountId = account.Id,
            Currency = account.Currency,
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
}
