using System.Net;
using System.Net.Http.Json;
using FintechLedger.Api.Common.Pagination;
using FintechLedger.Api.Database;
using FintechLedger.Api.Features.Transactions.ListTransactions;
using FintechLedger.Domain.Entities;
using FintechLedger.Domain.Enums;
using FintechLedger.Tests.Integration.Fixtures;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using LedgerTransaction = FintechLedger.Domain.Entities.Transaction;

namespace FintechLedger.Tests.Integration.Features.Transactions;

public sealed class ListTransactionsTests(IntegrationTestFixture fixture)
    : IntegrationTest(fixture)
{
    [Fact]
    public async Task ListTransactions_WithFilters_ReturnsOnlyMatchingTransaction()
    {
        DateTime timestamp = DateTime.UtcNow;
        Account targetAccount = CreateAccount("List Target", timestamp);
        Account otherAccount = CreateAccount("List Other", timestamp);
        Account counterparty = CreateAccount("List Counterparty", timestamp);
        LedgerTransaction matching = CreateTransaction(
            TransactionType.PixIn,
            TransactionStatus.Committed,
            timestamp,
            targetAccount,
            counterparty);
        LedgerTransaction differentType = CreateTransaction(
            TransactionType.TedIn,
            TransactionStatus.Committed,
            timestamp.AddSeconds(-1),
            targetAccount,
            counterparty);
        LedgerTransaction differentAccount = CreateTransaction(
            TransactionType.PixIn,
            TransactionStatus.Committed,
            timestamp.AddSeconds(-2),
            otherAccount,
            counterparty);
        LedgerTransaction differentStatus = CreateTransaction(
            TransactionType.PixIn,
            TransactionStatus.Voided,
            timestamp.AddSeconds(-3),
            targetAccount,
            counterparty);

        await SeedAsync(
            [targetAccount, otherAccount, counterparty],
            [matching, differentType, differentAccount, differentStatus]);

        HttpResponseMessage response = await Client.GetAsync(
            $"/api/v1/transactions?type=PIX_IN&status=COMMITTED&accountId={targetAccount.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        PagedResponse<ListTransactionsResponse>? content =
            await response.Content.ReadFromJsonAsync<PagedResponse<ListTransactionsResponse>>();

        content.Should().NotBeNull();
        content!.Items.Should().ContainSingle();
        content.Items[0].Id.Should().Be(matching.Id);
        content.TotalCount.Should().Be(1);
        content.TotalPages.Should().Be(1);
    }

    [Fact]
    public async Task ListTransactions_WithDateRange_IncludesBoundaryDates()
    {
        DateTime timestamp = DateTime.UtcNow;
        Account targetAccount = CreateAccount("Date Target", timestamp);
        Account counterparty = CreateAccount("Date Counterparty", timestamp);
        LedgerTransaction before = CreateTransaction(
            TransactionType.Deposit,
            TransactionStatus.Committed,
            timestamp.AddSeconds(-1),
            targetAccount,
            counterparty);
        LedgerTransaction atStart = CreateTransaction(
            TransactionType.Deposit,
            TransactionStatus.Committed,
            timestamp,
            targetAccount,
            counterparty);
        LedgerTransaction atEnd = CreateTransaction(
            TransactionType.Deposit,
            TransactionStatus.Committed,
            timestamp.AddMinutes(1),
            targetAccount,
            counterparty);
        LedgerTransaction after = CreateTransaction(
            TransactionType.Deposit,
            TransactionStatus.Committed,
            timestamp.AddMinutes(1).AddSeconds(1),
            targetAccount,
            counterparty);

        await SeedAsync(
            [targetAccount, counterparty],
            [before, atStart, atEnd, after]);

        string startDate = Uri.EscapeDataString(timestamp.ToString("O"));
        string endDate = Uri.EscapeDataString(timestamp.AddMinutes(1).ToString("O"));
        HttpResponseMessage response = await Client.GetAsync(
            $"/api/v1/transactions?accountId={targetAccount.Id}&startDate={startDate}&endDate={endDate}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        PagedResponse<ListTransactionsResponse>? content =
            await response.Content.ReadFromJsonAsync<PagedResponse<ListTransactionsResponse>>();

        content.Should().NotBeNull();
        content!.Items.Select(transaction => transaction.Id)
            .Should()
            .Equal(atEnd.Id, atStart.Id);
        content.TotalCount.Should().Be(2);
    }

    [Fact]
    public async Task ListTransactions_WithPagination_ReturnsRequestedPageOrderedByCreatedAt()
    {
        DateTime timestamp = DateTime.UtcNow;
        Account targetAccount = CreateAccount("Page Target", timestamp);
        Account counterparty = CreateAccount("Page Counterparty", timestamp);
        LedgerTransaction oldest = CreateTransaction(
            TransactionType.Fee,
            TransactionStatus.Committed,
            timestamp.AddMinutes(-2),
            targetAccount,
            counterparty);
        LedgerTransaction middle = CreateTransaction(
            TransactionType.Fee,
            TransactionStatus.Committed,
            timestamp.AddMinutes(-1),
            targetAccount,
            counterparty);
        LedgerTransaction newest = CreateTransaction(
            TransactionType.Fee,
            TransactionStatus.Committed,
            timestamp,
            targetAccount,
            counterparty);

        await SeedAsync(
            [targetAccount, counterparty],
            [oldest, middle, newest]);

        HttpResponseMessage response = await Client.GetAsync(
            $"/api/v1/transactions?accountId={targetAccount.Id}&page=2&pageSize=2");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        PagedResponse<ListTransactionsResponse>? content =
            await response.Content.ReadFromJsonAsync<PagedResponse<ListTransactionsResponse>>();

        content.Should().NotBeNull();
        content!.Items.Should().ContainSingle();
        content.Items[0].Id.Should().Be(oldest.Id);
        content.Page.Should().Be(2);
        content.PageSize.Should().Be(2);
        content.TotalCount.Should().Be(3);
        content.TotalPages.Should().Be(2);
    }

    [Fact]
    public async Task ListTransactions_WithoutPaginationParameters_UsesDefaults()
    {
        HttpResponseMessage response = await Client.GetAsync("/api/v1/transactions");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        PagedResponse<ListTransactionsResponse>? content =
            await response.Content.ReadFromJsonAsync<PagedResponse<ListTransactionsResponse>>();

        content.Should().NotBeNull();
        content!.Page.Should().Be(1);
        content.PageSize.Should().Be(20);
    }

    [Theory]
    [InlineData("/api/v1/transactions?type=unknown")]
    [InlineData("/api/v1/transactions?status=0")]
    [InlineData("/api/v1/transactions?accountId=not-a-guid")]
    [InlineData("/api/v1/transactions?startDate=not-a-date")]
    [InlineData("/api/v1/transactions?startDate=2026-06-11T00:00:00Z&endDate=2026-06-10T00:00:00Z")]
    [InlineData("/api/v1/transactions?page=0")]
    [InlineData("/api/v1/transactions?page=invalid")]
    [InlineData("/api/v1/transactions?pageSize=101")]
    public async Task ListTransactions_WithInvalidQuery_Returns400(string uri)
    {
        HttpResponseMessage response = await Client.GetAsync(uri);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private static Account CreateAccount(string name, DateTime timestamp) =>
        new()
        {
            Id = Guid.NewGuid(),
            ExternalId = $"list-transaction:{Guid.NewGuid()}",
            Name = name,
            Type = AccountType.Asset,
            Currency = "BRL",
            Status = AccountStatus.Active,
            CreatedAt = timestamp,
            UpdatedAt = timestamp
        };

    private static LedgerTransaction CreateTransaction(
        TransactionType type,
        TransactionStatus status,
        DateTime timestamp,
        Account debitAccount,
        Account creditAccount)
    {
        Guid transactionId = Guid.NewGuid();

        return new LedgerTransaction
        {
            Id = transactionId,
            IdempotencyKey = $"list-transaction:{Guid.NewGuid()}",
            Type = type,
            Description = "List transaction test",
            Status = status,
            Entries = new List<Entry>
            {
                CreateEntry(transactionId, debitAccount.Id, EntryDirection.Debit, timestamp),
                CreateEntry(transactionId, creditAccount.Id, EntryDirection.Credit, timestamp)
            },
            CreatedAt = timestamp,
            CommittedAt = status == TransactionStatus.Committed ? timestamp : null,
            VoidedAt = status == TransactionStatus.Voided ? timestamp : null
        };
    }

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
            Amount = 1000,
            Currency = "BRL",
            CreatedAt = timestamp
        };

    private async Task SeedAsync(
        IReadOnlyList<Account> accounts,
        IReadOnlyList<LedgerTransaction> transactions)
    {
        Balance[] balances = accounts
            .Select(account => new Balance
            {
                AccountId = account.Id,
                Currency = account.Currency,
                UpdatedAt = account.UpdatedAt
            })
            .ToArray();

        await using AsyncServiceScope scope = CreateScope();
        FintechLedgerDbContext dbContext =
            scope.ServiceProvider.GetRequiredService<FintechLedgerDbContext>();

        dbContext.Accounts.AddRange(accounts);
        dbContext.Balances.AddRange(balances);
        dbContext.Transactions.AddRange(transactions);
        await dbContext.SaveChangesAsync();
    }
}
