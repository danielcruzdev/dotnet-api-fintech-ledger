using System.Net;
using System.Net.Http.Json;
using FintechLedger.Api.Database;
using FintechLedger.Api.Features.Accounts.CreateAccount;
using FintechLedger.Domain.Entities;
using FintechLedger.Domain.Enums;
using FintechLedger.Tests.Integration.Fixtures;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FintechLedger.Tests.Integration.Features.Accounts;

public sealed class CreateAccountTests(IntegrationTestFixture fixture)
    : IntegrationTest(fixture)
{
    [Fact]
    public async Task CreateAccount_WithValidData_Returns201AndCreatesZeroBalance()
    {
        CreateAccountCommand command = new(
            "Customer Wallet",
            AccountType.Liability,
            "BRL",
            new Dictionary<string, object>
            {
                ["customerTier"] = "premium"
            },
            ExternalId: $"customer:{Guid.NewGuid()}");

        HttpResponseMessage response = await Client.PostAsJsonAsync("/api/v1/accounts", command);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        CreateAccountResponse? content =
            await response.Content.ReadFromJsonAsync<CreateAccountResponse>();

        content.Should().NotBeNull();
        content!.Id.Should().NotBeEmpty();
        content.Name.Should().Be(command.Name);
        content.Type.Should().Be(command.Type);
        content.Currency.Should().Be(command.Currency);
        content.Status.Should().Be(AccountStatus.Active);

        await using AsyncServiceScope scope = CreateScope();
        FintechLedgerDbContext dbContext =
            scope.ServiceProvider.GetRequiredService<FintechLedgerDbContext>();

        Account account = await dbContext.Accounts.SingleAsync(account => account.Id == content.Id);
        Balance balance =
            await dbContext.Balances.SingleAsync(balance => balance.AccountId == content.Id);

        account.ExternalId.Should().Be(command.ExternalId);
        account.Metadata.Should().ContainKey("customerTier");
        balance.Currency.Should().Be(command.Currency);
        balance.Available.Should().Be(0);
        balance.OnHold.Should().Be(0);
        balance.TotalDebits.Should().Be(0);
        balance.TotalCredits.Should().Be(0);
        balance.Version.Should().Be(0);
    }

    [Fact]
    public async Task CreateAccount_WithInvalidData_Returns400()
    {
        CreateAccountCommand command = new(string.Empty, AccountType.Asset, "brl");

        HttpResponseMessage response = await Client.PostAsJsonAsync("/api/v1/accounts", command);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
        string content = await response.Content.ReadAsStringAsync();
        content.Should().Contain(nameof(command.Name));
        content.Should().Contain(nameof(command.Currency));
    }

    [Fact]
    public async Task CreateAccount_WithInvalidType_Returns400()
    {
        object request = new
        {
            name = "Invalid Type Account",
            type = "UNKNOWN",
            currency = "BRL"
        };

        HttpResponseMessage response = await Client.PostAsJsonAsync("/api/v1/accounts", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
