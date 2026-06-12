using System.Net;
using System.Net.Http.Json;
using FintechLedger.Api.Database;
using FintechLedger.Api.Features.Transactions.VoidTransaction;
using FintechLedger.Domain.Entities;
using FintechLedger.Domain.Enums;
using FintechLedger.Tests.Integration.Fixtures;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using LedgerTransaction = FintechLedger.Domain.Entities.Transaction;

namespace FintechLedger.Tests.Integration.Features.Transactions;

public sealed class VoidTransactionTests(IntegrationTestFixture fixture)
    : IntegrationTest(fixture)
{
    [Fact]
    public async Task VoidTransaction_WhenCommitted_CreatesReversalAndRestoresBalances()
    {
        TransactionSeed seed = await SeedCommittedTransactionAsync();

        HttpResponseMessage response =
            await Client.PostAsync($"/api/v1/transactions/{seed.TransactionId}/void", null);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        VoidTransactionResponse? content =
            await response.Content.ReadFromJsonAsync<VoidTransactionResponse>();

        content.Should().NotBeNull();
        content!.Type.Should().Be(TransactionType.Adjustment);
        content.Status.Should().Be(TransactionStatus.Committed);
        content.Description.Should().Be($"Reversal of {seed.TransactionId}");
        content.Entries.Should().HaveCount(2);
        content.Entries.Should().ContainSingle(entry =>
            entry.AccountId == seed.AssetAccountId
            && entry.Direction == EntryDirection.Credit
            && entry.Amount == seed.Amount);
        content.Entries.Should().ContainSingle(entry =>
            entry.AccountId == seed.LiabilityAccountId
            && entry.Direction == EntryDirection.Debit
            && entry.Amount == seed.Amount);

        LedgerTransaction original = await GetTransactionAsync(seed.TransactionId);
        original.Status.Should().Be(TransactionStatus.Voided);
        original.VoidedAt.Should().NotBeNull();
        original.Type.Should().Be(TransactionType.PixIn);
        original.Description.Should().Be("Transaction to reverse");
        original.Entries.Should().HaveCount(2);
        original.Entries.Should().ContainSingle(entry =>
            entry.AccountId == seed.AssetAccountId
            && entry.Direction == EntryDirection.Debit
            && entry.Amount == seed.Amount);
        original.Entries.Should().ContainSingle(entry =>
            entry.AccountId == seed.LiabilityAccountId
            && entry.Direction == EntryDirection.Credit
            && entry.Amount == seed.Amount);

        Balance assetBalance = await GetBalanceAsync(seed.AssetAccountId);
        assetBalance.Available.Should().Be(0);
        assetBalance.TotalDebits.Should().Be(seed.Amount);
        assetBalance.TotalCredits.Should().Be(seed.Amount);
        assetBalance.Version.Should().Be(2);

        Balance liabilityBalance = await GetBalanceAsync(seed.LiabilityAccountId);
        liabilityBalance.Available.Should().Be(0);
        liabilityBalance.TotalDebits.Should().Be(seed.Amount);
        liabilityBalance.TotalCredits.Should().Be(seed.Amount);
        liabilityBalance.Version.Should().Be(2);
    }

    [Fact]
    public async Task VoidTransaction_WhenAlreadyVoided_Returns409()
    {
        TransactionSeed seed = await SeedCommittedTransactionAsync();

        HttpResponseMessage first =
            await Client.PostAsync($"/api/v1/transactions/{seed.TransactionId}/void", null);
        HttpResponseMessage second =
            await Client.PostAsync($"/api/v1/transactions/{seed.TransactionId}/void", null);

        first.StatusCode.Should().Be(HttpStatusCode.Created);
        second.StatusCode.Should().Be(HttpStatusCode.Conflict);
        string content = await second.Content.ReadAsStringAsync();
        content.Should().Contain("Transactions.AlreadyVoided");
    }

    [Fact]
    public async Task VoidTransaction_WithConcurrentRequests_CreatesSingleReversal()
    {
        TransactionSeed seed = await SeedCommittedTransactionAsync();
        string uri = $"/api/v1/transactions/{seed.TransactionId}/void";

        HttpResponseMessage[] responses = await Task.WhenAll(
            Client.PostAsync(uri, null),
            Client.PostAsync(uri, null));

        responses.Count(response => response.StatusCode == HttpStatusCode.Created).Should().Be(1);
        responses.Count(response => response.StatusCode == HttpStatusCode.Conflict).Should().Be(1);

        int reversalCount = await CountReversalsAsync(seed.TransactionId);
        reversalCount.Should().Be(1);
    }

    [Fact]
    public async Task VoidTransaction_WhenLiabilityBalanceIsInsufficient_Returns422()
    {
        TransactionSeed seed = await SeedCommittedTransactionAsync(liabilityAvailable: 0);

        HttpResponseMessage response =
            await Client.PostAsync($"/api/v1/transactions/{seed.TransactionId}/void", null);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        string content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("Accounts.InsufficientBalanceForReversal");

        LedgerTransaction original = await GetTransactionAsync(seed.TransactionId);
        original.Status.Should().Be(TransactionStatus.Committed);
        original.VoidedAt.Should().BeNull();
        (await CountReversalsAsync(seed.TransactionId)).Should().Be(0);
    }

    [Fact]
    public async Task VoidTransaction_WhenNotFound_Returns404()
    {
        HttpResponseMessage response =
            await Client.PostAsync($"/api/v1/transactions/{Guid.NewGuid()}/void", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        string content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("Transactions.NotFound");
    }

    [Fact]
    public async Task VoidTransaction_WhenIdIsInvalid_Returns400()
    {
        HttpResponseMessage response =
            await Client.PostAsync("/api/v1/transactions/not-a-guid/void", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private async Task<TransactionSeed> SeedCommittedTransactionAsync(decimal? liabilityAvailable = null)
    {
        const decimal amount = 100.50m;
        DateTime timestamp = DateTime.UtcNow.AddMinutes(-1);
        Account asset = CreateAccount("Void Asset", AccountType.Asset, timestamp);
        Account liability = CreateAccount("Void Liability", AccountType.Liability, timestamp);
        Guid transactionId = Guid.NewGuid();
        LedgerTransaction transaction = new()
        {
            Id = transactionId,
            IdempotencyKey = $"void-test:{Guid.NewGuid()}",
            Type = TransactionType.PixIn,
            Description = "Transaction to reverse",
            Status = TransactionStatus.Committed,
            Entries = new List<Entry>
            {
                CreateEntry(transactionId, asset.Id, EntryDirection.Debit, amount, timestamp),
                CreateEntry(transactionId, liability.Id, EntryDirection.Credit, amount, timestamp)
            },
            CreatedAt = timestamp,
            CommittedAt = timestamp
        };

        Balance assetBalance = CreateBalance(asset, amount, amount, 0, timestamp);
        Balance liabilityBalance = CreateBalance(
            liability,
            liabilityAvailable ?? amount,
            0,
            amount,
            timestamp);

        await using AsyncServiceScope scope = CreateScope();
        FintechLedgerDbContext dbContext =
            scope.ServiceProvider.GetRequiredService<FintechLedgerDbContext>();

        dbContext.Accounts.AddRange(asset, liability);
        dbContext.Balances.AddRange(assetBalance, liabilityBalance);
        dbContext.Transactions.Add(transaction);
        await dbContext.SaveChangesAsync();

        return new TransactionSeed(transactionId, asset.Id, liability.Id, amount);
    }

    private static Account CreateAccount(string name, AccountType type, DateTime timestamp) =>
        new()
        {
            Id = Guid.NewGuid(),
            ExternalId = $"void-test:{Guid.NewGuid()}",
            Name = name,
            Type = type,
            Currency = "BRL",
            Status = AccountStatus.Active,
            CreatedAt = timestamp,
            UpdatedAt = timestamp
        };

    private static Balance CreateBalance(
        Account account,
        decimal available,
        decimal totalDebits,
        decimal totalCredits,
        DateTime timestamp) =>
        new()
        {
            AccountId = account.Id,
            Currency = account.Currency,
            Available = available,
            TotalDebits = totalDebits,
            TotalCredits = totalCredits,
            Version = 1,
            UpdatedAt = timestamp
        };

    private static Entry CreateEntry(
        Guid transactionId,
        Guid accountId,
        EntryDirection direction,
        decimal amount,
        DateTime timestamp) =>
        new()
        {
            Id = Guid.NewGuid(),
            TransactionId = transactionId,
            AccountId = accountId,
            Direction = direction,
            Amount = amount,
            Currency = "BRL",
            CreatedAt = timestamp
        };

    private async Task<LedgerTransaction> GetTransactionAsync(Guid transactionId)
    {
        await using AsyncServiceScope scope = CreateScope();
        FintechLedgerDbContext dbContext =
            scope.ServiceProvider.GetRequiredService<FintechLedgerDbContext>();

        return await dbContext.Transactions
            .AsNoTracking()
            .Include(transaction => transaction.Entries)
            .SingleAsync(transaction => transaction.Id == transactionId);
    }

    private async Task<Balance> GetBalanceAsync(Guid accountId)
    {
        await using AsyncServiceScope scope = CreateScope();
        FintechLedgerDbContext dbContext =
            scope.ServiceProvider.GetRequiredService<FintechLedgerDbContext>();

        return await dbContext.Balances
            .AsNoTracking()
            .SingleAsync(balance => balance.AccountId == accountId);
    }

    private async Task<int> CountReversalsAsync(Guid originalTransactionId)
    {
        await using AsyncServiceScope scope = CreateScope();
        FintechLedgerDbContext dbContext =
            scope.ServiceProvider.GetRequiredService<FintechLedgerDbContext>();

        return await dbContext.Transactions.CountAsync(transaction =>
            transaction.IdempotencyKey == $"reversal:{originalTransactionId}");
    }

    private sealed record TransactionSeed(
        Guid TransactionId,
        Guid AssetAccountId,
        Guid LiabilityAccountId,
        decimal Amount);
}
