using System.Net;
using System.Net.Http.Json;
using FintechLedger.Api.Database;
using FintechLedger.Api.Features.Transactions.GetTransactionById;
using FintechLedger.Domain.Entities;
using FintechLedger.Domain.Enums;
using FintechLedger.Tests.Integration.Fixtures;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using LedgerTransaction = FintechLedger.Domain.Entities.Transaction;

namespace FintechLedger.Tests.Integration.Features.Transactions;

public sealed class GetTransactionByIdTests(IntegrationTestFixture fixture)
    : IntegrationTest(fixture)
{
    [Fact]
    public async Task GetTransactionById_WhenExists_Returns200WithCompleteEntries()
    {
        LedgerTransaction transaction = await SeedTransactionAsync();

        HttpResponseMessage response =
            await Client.GetAsync($"/api/v1/transactions/{transaction.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        GetTransactionByIdResponse? content =
            await response.Content.ReadFromJsonAsync<GetTransactionByIdResponse>();

        content.Should().NotBeNull();
        content!.Id.Should().Be(transaction.Id);
        content.IdempotencyKey.Should().Be(transaction.IdempotencyKey);
        content.Type.Should().Be(transaction.Type);
        content.Description.Should().Be(transaction.Description);
        content.Status.Should().Be(TransactionStatus.Committed);
        content.Metadata.Should().ContainKey("source");
        content.Entries.Should().HaveCount(2);
        content.Entries.Should().OnlyContain(entry =>
            entry.TransactionId == transaction.Id
            && entry.Amount == 7500
            && entry.Currency == "BRL");
        content.Entries.Select(entry => entry.Direction)
            .Should()
            .BeEquivalentTo([EntryDirection.Debit, EntryDirection.Credit]);
        content.CreatedAt.Should().BeCloseTo(transaction.CreatedAt, TimeSpan.FromMilliseconds(1));
        content.CommittedAt.Should().BeCloseTo(
            transaction.CommittedAt!.Value,
            TimeSpan.FromMilliseconds(1));
        content.VoidedAt.Should().BeNull();
    }

    [Fact]
    public async Task GetTransactionById_WhenNotExists_Returns404()
    {
        Guid transactionId = Guid.NewGuid();

        HttpResponseMessage response =
            await Client.GetAsync($"/api/v1/transactions/{transactionId}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        string content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("Transactions.NotFound");
    }

    [Fact]
    public async Task GetTransactionById_WhenIdIsInvalid_Returns400()
    {
        HttpResponseMessage response =
            await Client.GetAsync("/api/v1/transactions/not-a-guid");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private async Task<LedgerTransaction> SeedTransactionAsync()
    {
        DateTime timestamp = DateTime.UtcNow;
        Account asset = CreateAccount("Get Transaction Asset", AccountType.Asset, timestamp);
        Account liability =
            CreateAccount("Get Transaction Liability", AccountType.Liability, timestamp);
        Guid transactionId = Guid.NewGuid();
        Entry debit = CreateEntry(
            transactionId,
            asset.Id,
            EntryDirection.Debit,
            timestamp);
        Entry credit = CreateEntry(
            transactionId,
            liability.Id,
            EntryDirection.Credit,
            timestamp);
        LedgerTransaction transaction = new()
        {
            Id = transactionId,
            IdempotencyKey = $"get-transaction:{Guid.NewGuid()}",
            Type = TransactionType.PixIn,
            Description = "Complete transaction lookup",
            Status = TransactionStatus.Committed,
            Metadata = new Dictionary<string, object>
            {
                ["source"] = "integration-test"
            },
            Entries = new List<Entry>
            {
                debit,
                credit
            },
            CreatedAt = timestamp,
            CommittedAt = timestamp
        };

        await using AsyncServiceScope scope = CreateScope();
        FintechLedgerDbContext dbContext =
            scope.ServiceProvider.GetRequiredService<FintechLedgerDbContext>();

        dbContext.Accounts.AddRange(asset, liability);
        dbContext.Balances.AddRange(
            CreateBalance(asset, timestamp),
            CreateBalance(liability, timestamp));
        dbContext.Transactions.Add(transaction);
        await dbContext.SaveChangesAsync();

        return transaction;
    }

    private static Account CreateAccount(string name, AccountType type, DateTime timestamp) =>
        new()
        {
            Id = Guid.NewGuid(),
            ExternalId = $"get-transaction:{Guid.NewGuid()}",
            Name = name,
            Type = type,
            Currency = "BRL",
            Status = AccountStatus.Active,
            CreatedAt = timestamp,
            UpdatedAt = timestamp
        };

    private static Balance CreateBalance(Account account, DateTime timestamp) =>
        new()
        {
            AccountId = account.Id,
            Currency = account.Currency,
            UpdatedAt = timestamp
        };

    private static Entry CreateEntry(
        Guid transactionId,
        Guid accountId,
        EntryDirection direction,
        DateTime timestamp) =>
        new()
        {
            Id = Guid.NewGuid(),
            TransactionId = transactionId,
            AccountId = accountId,
            Direction = direction,
            Amount = 7500,
            Currency = "BRL",
            CreatedAt = timestamp
        };
}
