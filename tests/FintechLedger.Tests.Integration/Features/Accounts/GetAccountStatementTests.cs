using System.Net;
using System.Net.Http.Json;
using FintechLedger.Api.Common.Pagination;
using FintechLedger.Api.Database;
using FintechLedger.Api.Features.Accounts.GetAccountStatement;
using FintechLedger.Domain.Entities;
using FintechLedger.Domain.Enums;
using FintechLedger.Tests.Integration.Fixtures;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using LedgerTransaction = FintechLedger.Domain.Entities.Transaction;

namespace FintechLedger.Tests.Integration.Features.Accounts;

public sealed class GetAccountStatementTests(IntegrationTestFixture fixture)
    : IntegrationTest(fixture)
{
    [Fact]
    public async Task GetAccountStatement_ReturnsPaginatedEntriesWithTransactionData()
    {
        DateTime timestamp = DateTime.UtcNow;
        StatementSeed seed = await SeedStatementAsync(
            timestamp.AddMinutes(-2),
            timestamp.AddMinutes(-1),
            timestamp);

        HttpResponseMessage response = await Client.GetAsync(
            $"/api/v1/accounts/{seed.AccountId}/statement?page=1&pageSize=2");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        PagedResponse<GetAccountStatementResponse>? content =
            await response.Content.ReadFromJsonAsync<PagedResponse<GetAccountStatementResponse>>();

        content.Should().NotBeNull();
        content!.Items.Should().HaveCount(2);
        content.Items.Select(item => item.Id).Should().Equal(
            seed.TargetEntries[2].Id,
            seed.TargetEntries[1].Id);
        content.Items[0].TransactionType.Should().Be(TransactionType.PixIn);
        content.Items[0].Description.Should().Be("Statement entry 3");
        content.Items[0].Amount.Should().Be(3000);
        content.TotalCount.Should().Be(3);
        content.TotalPages.Should().Be(2);
    }

    [Fact]
    public async Task GetAccountStatement_WithDateRange_ReturnsInclusiveFilteredEntries()
    {
        DateTime timestamp = DateTime.UtcNow;
        StatementSeed seed = await SeedStatementAsync(
            timestamp.AddMinutes(-2),
            timestamp.AddMinutes(-1),
            timestamp);
        string startDate = Uri.EscapeDataString(seed.TargetEntries[1].CreatedAt.ToString("O"));
        string endDate = Uri.EscapeDataString(seed.TargetEntries[2].CreatedAt.ToString("O"));

        HttpResponseMessage response = await Client.GetAsync(
            $"/api/v1/accounts/{seed.AccountId}/statement"
            + $"?startDate={startDate}&endDate={endDate}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        PagedResponse<GetAccountStatementResponse>? content =
            await response.Content.ReadFromJsonAsync<PagedResponse<GetAccountStatementResponse>>();

        content.Should().NotBeNull();
        content!.Items.Select(item => item.Id).Should().Equal(
            seed.TargetEntries[2].Id,
            seed.TargetEntries[1].Id);
        content.TotalCount.Should().Be(2);
    }

    [Fact]
    public async Task GetAccountStatement_WhenAccountHasNoEntries_ReturnsEmptyPage()
    {
        Guid accountId = await SeedEmptyAccountAsync();

        HttpResponseMessage response =
            await Client.GetAsync($"/api/v1/accounts/{accountId}/statement");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        PagedResponse<GetAccountStatementResponse>? content =
            await response.Content.ReadFromJsonAsync<PagedResponse<GetAccountStatementResponse>>();

        content.Should().NotBeNull();
        content!.Items.Should().BeEmpty();
        content.Page.Should().Be(1);
        content.PageSize.Should().Be(50);
        content.TotalCount.Should().Be(0);
        content.TotalPages.Should().Be(0);
    }

    [Fact]
    public async Task GetAccountStatement_WhenAccountDoesNotExist_Returns404()
    {
        Guid accountId = Guid.NewGuid();

        HttpResponseMessage response =
            await Client.GetAsync($"/api/v1/accounts/{accountId}/statement");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        string content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("Accounts.NotFound");
    }

    [Theory]
    [InlineData("/api/v1/accounts/not-a-guid/statement")]
    [InlineData("/api/v1/accounts/00000000-0000-0000-0000-000000000001/statement?startDate=invalid")]
    [InlineData("/api/v1/accounts/00000000-0000-0000-0000-000000000001/statement?page=0")]
    [InlineData("/api/v1/accounts/00000000-0000-0000-0000-000000000001/statement?page=invalid")]
    [InlineData("/api/v1/accounts/00000000-0000-0000-0000-000000000001/statement?pageSize=201")]
    [InlineData("/api/v1/accounts/00000000-0000-0000-0000-000000000001/statement?startDate=2026-06-10T12%3A00%3A00Z&endDate=2026-06-10T11%3A00%3A00Z")]
    public async Task GetAccountStatement_WithInvalidQuery_Returns400(string uri)
    {
        HttpResponseMessage response = await Client.GetAsync(uri);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private async Task<StatementSeed> SeedStatementAsync(params DateTime[] entryDates)
    {
        DateTime timestamp = entryDates.Min();
        Account targetAccount = CreateAccount("Statement Target", timestamp);
        Account counterpartyAccount = CreateAccount("Statement Counterparty", timestamp);

        LedgerTransaction[] transactions = entryDates
            .Select((entryDate, index) => new LedgerTransaction
            {
                Id = Guid.NewGuid(),
                IdempotencyKey = $"statement:{Guid.NewGuid()}",
                Type = TransactionType.PixIn,
                Description = $"Statement entry {index + 1}",
                Status = TransactionStatus.Committed,
                CreatedAt = entryDate,
                CommittedAt = entryDate
            })
            .ToArray();

        Entry[] targetEntries = transactions
            .Select((transaction, index) => new Entry
            {
                Id = Guid.NewGuid(),
                TransactionId = transaction.Id,
                AccountId = targetAccount.Id,
                Direction = EntryDirection.Credit,
                Amount = (index + 1) * 1000L,
                Currency = "BRL",
                CreatedAt = entryDates[index]
            })
            .ToArray();

        Entry[] counterpartyEntries = transactions
            .Select((transaction, index) => new Entry
            {
                Id = Guid.NewGuid(),
                TransactionId = transaction.Id,
                AccountId = counterpartyAccount.Id,
                Direction = EntryDirection.Debit,
                Amount = (index + 1) * 1000L,
                Currency = "BRL",
                CreatedAt = entryDates[index]
            })
            .ToArray();

        await using AsyncServiceScope scope = CreateScope();
        FintechLedgerDbContext dbContext =
            scope.ServiceProvider.GetRequiredService<FintechLedgerDbContext>();

        dbContext.Accounts.AddRange(targetAccount, counterpartyAccount);
        dbContext.Balances.AddRange(
            CreateBalance(targetAccount, timestamp),
            CreateBalance(counterpartyAccount, timestamp));
        dbContext.Transactions.AddRange(transactions);
        dbContext.Entries.AddRange(targetEntries.Concat(counterpartyEntries));
        await dbContext.SaveChangesAsync();

        return new StatementSeed(targetAccount.Id, targetEntries);
    }

    private async Task<Guid> SeedEmptyAccountAsync()
    {
        DateTime timestamp = DateTime.UtcNow;
        Account account = CreateAccount("Empty Statement", timestamp);

        await using AsyncServiceScope scope = CreateScope();
        FintechLedgerDbContext dbContext =
            scope.ServiceProvider.GetRequiredService<FintechLedgerDbContext>();

        dbContext.Accounts.Add(account);
        dbContext.Balances.Add(CreateBalance(account, timestamp));
        await dbContext.SaveChangesAsync();

        return account.Id;
    }

    private static Account CreateAccount(string name, DateTime timestamp) =>
        new()
        {
            Id = Guid.NewGuid(),
            ExternalId = $"statement-test:{Guid.NewGuid()}",
            Name = name,
            Type = AccountType.Asset,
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

    private sealed record StatementSeed(Guid AccountId, Entry[] TargetEntries);
}
