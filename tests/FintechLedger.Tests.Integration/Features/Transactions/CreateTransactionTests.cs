using System.Net;
using System.Net.Http.Json;
using FintechLedger.Api.Database;
using FintechLedger.Api.Features.Transactions.CreateTransaction;
using FintechLedger.Domain.Entities;
using FintechLedger.Domain.Enums;
using FintechLedger.Tests.Integration.Fixtures;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FintechLedger.Tests.Integration.Features.Transactions;

public sealed class CreateTransactionTests(IntegrationTestFixture fixture)
    : IntegrationTest(fixture)
{
    [Fact]
    public async Task CreateTransaction_DoubleEntry_BalancesUpdated()
    {
        AccountSeed accounts = await SeedAccountsAsync();
        object request = CreateRequest(
            $"transaction:{Guid.NewGuid()}",
            accounts.AssetAccountId,
            accounts.LiabilityAccountId,
            10000);

        HttpResponseMessage response =
            await Client.PostAsJsonAsync("/api/v1/transactions", request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        CreateTransactionResponse? content =
            await response.Content.ReadFromJsonAsync<CreateTransactionResponse>();

        content.Should().NotBeNull();
        content!.Status.Should().Be(TransactionStatus.Committed);
        content.Type.Should().Be(TransactionType.PixIn);
        content.Entries.Should().HaveCount(2);
        content.Entries.Should().OnlyContain(entry => entry.Amount == 10000);
        content.Entries.Should().OnlyContain(entry => entry.TransactionId == content.Id);

        Balance assetBalance = await GetBalanceAsync(accounts.AssetAccountId);
        assetBalance.Available.Should().Be(10000);
        assetBalance.TotalDebits.Should().Be(10000);
        assetBalance.TotalCredits.Should().Be(0);
        assetBalance.Version.Should().Be(1);

        Balance liabilityBalance = await GetBalanceAsync(accounts.LiabilityAccountId);
        liabilityBalance.Available.Should().Be(10000);
        liabilityBalance.TotalDebits.Should().Be(0);
        liabilityBalance.TotalCredits.Should().Be(10000);
        liabilityBalance.Version.Should().Be(1);
    }

    [Fact]
    public async Task CreateTransaction_WithDecimalAmount_PreservesAmount()
    {
        const decimal amount = 150.50m;
        AccountSeed accounts = await SeedAccountsAsync();
        object request = CreateRequest(
            $"decimal-amount:{Guid.NewGuid()}",
            accounts.AssetAccountId,
            accounts.LiabilityAccountId,
            amount);

        HttpResponseMessage response =
            await Client.PostAsJsonAsync("/api/v1/transactions", request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        CreateTransactionResponse? content =
            await response.Content.ReadFromJsonAsync<CreateTransactionResponse>();

        content.Should().NotBeNull();
        content!.Entries.Should().OnlyContain(entry => entry.Amount == amount);
        (await GetBalanceAsync(accounts.AssetAccountId)).Available.Should().Be(amount);
        (await GetBalanceAsync(accounts.LiabilityAccountId)).Available.Should().Be(amount);
    }

    [Fact]
    public async Task CreateTransaction_WithMoreThanTwoDecimalPlaces_Returns400()
    {
        AccountSeed accounts = await SeedAccountsAsync();
        object request = CreateRequest(
            $"invalid-decimal-scale:{Guid.NewGuid()}",
            accounts.AssetAccountId,
            accounts.LiabilityAccountId,
            150.501m);

        HttpResponseMessage response =
            await Client.PostAsJsonAsync("/api/v1/transactions", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        string content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("Amount must have at most two decimal places.");
    }

    [Fact]
    public async Task CreateTransaction_WithAmountAboveInt32_PreservesAmount()
    {
        const decimal amount = 3_000_000_000.25m;
        AccountSeed accounts = await SeedAccountsAsync();
        object request = CreateRequest(
            $"large-amount:{Guid.NewGuid()}",
            accounts.AssetAccountId,
            accounts.LiabilityAccountId,
            amount);

        HttpResponseMessage response =
            await Client.PostAsJsonAsync("/api/v1/transactions", request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        CreateTransactionResponse? content =
            await response.Content.ReadFromJsonAsync<CreateTransactionResponse>();

        content.Should().NotBeNull();
        content!.Entries.Should().OnlyContain(entry => entry.Amount == amount);
        (await GetBalanceAsync(accounts.AssetAccountId)).Available.Should().Be(amount);
        (await GetBalanceAsync(accounts.LiabilityAccountId)).Available.Should().Be(amount);
    }

    [Fact]
    public async Task CreateTransaction_Unbalanced_Returns400()
    {
        AccountSeed accounts = await SeedAccountsAsync();
        object request = new
        {
            idempotencyKey = $"transaction:{Guid.NewGuid()}",
            type = "PIX_IN",
            entries = new object[]
            {
                new
                {
                    accountId = accounts.AssetAccountId,
                    direction = "DEBIT",
                    amount = 1000,
                    currency = "BRL"
                },
                new
                {
                    accountId = accounts.LiabilityAccountId,
                    direction = "CREDIT",
                    amount = 999,
                    currency = "BRL"
                }
            }
        };

        HttpResponseMessage response =
            await Client.PostAsJsonAsync("/api/v1/transactions", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateTransaction_WithDifferentCurrencies_Returns400WithoutPersistingChanges()
    {
        AccountSeed accounts = await SeedAccountsAsync();
        string idempotencyKey = $"different-currencies:{Guid.NewGuid()}";
        object request = new
        {
            idempotencyKey,
            type = "PIX_IN",
            entries = new object[]
            {
                new
                {
                    accountId = accounts.AssetAccountId,
                    direction = "DEBIT",
                    amount = 1000,
                    currency = "BRL"
                },
                new
                {
                    accountId = accounts.LiabilityAccountId,
                    direction = "CREDIT",
                    amount = 1000,
                    currency = "USD"
                }
            }
        };

        HttpResponseMessage response =
            await Client.PostAsJsonAsync("/api/v1/transactions", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
        (await TransactionExistsAsync(idempotencyKey)).Should().BeFalse();
        (await GetBalanceAsync(accounts.AssetAccountId)).Available.Should().Be(0);
        (await GetBalanceAsync(accounts.LiabilityAccountId)).Available.Should().Be(0);
    }

    [Fact]
    public async Task CreateTransaction_WithSameIdempotencyKey_ReturnsExistingTransaction()
    {
        AccountSeed accounts = await SeedAccountsAsync();
        string idempotencyKey = $"transaction:{Guid.NewGuid()}";
        object request = CreateRequest(
            idempotencyKey,
            accounts.AssetAccountId,
            accounts.LiabilityAccountId,
            5000);

        HttpResponseMessage firstResponse =
            await Client.PostAsJsonAsync("/api/v1/transactions", request);
        HttpResponseMessage secondResponse =
            await Client.PostAsJsonAsync("/api/v1/transactions", request);

        firstResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        secondResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        CreateTransactionResponse? first =
            await firstResponse.Content.ReadFromJsonAsync<CreateTransactionResponse>();
        CreateTransactionResponse? second =
            await secondResponse.Content.ReadFromJsonAsync<CreateTransactionResponse>();

        second!.Id.Should().Be(first!.Id);
        (await GetBalanceAsync(accounts.AssetAccountId)).Available.Should().Be(5000);
        (await GetBalanceAsync(accounts.LiabilityAccountId)).Available.Should().Be(5000);
    }

    [Fact]
    public async Task CreateTransaction_WithConcurrentSameIdempotencyKey_CreatesOnce()
    {
        AccountSeed accounts = await SeedAccountsAsync();
        string idempotencyKey = $"same-key:{Guid.NewGuid()}";
        object request = CreateRequest(
            idempotencyKey,
            accounts.AssetAccountId,
            accounts.LiabilityAccountId,
            2500);

        HttpResponseMessage[] responses = await Task.WhenAll(
            Enumerable.Range(0, 5)
                .Select(_ => Client.PostAsJsonAsync("/api/v1/transactions", request)));

        responses.Count(response => response.StatusCode == HttpStatusCode.Created).Should().Be(1);
        responses.Count(response => response.StatusCode == HttpStatusCode.OK).Should().Be(4);

        CreateTransactionResponse?[] contents = await Task.WhenAll(
            responses.Select(response =>
                response.Content.ReadFromJsonAsync<CreateTransactionResponse>()));

        contents.Select(content => content!.Id).Distinct().Should().ContainSingle();
        (await GetBalanceAsync(accounts.AssetAccountId)).Available.Should().Be(2500);
        (await GetBalanceAsync(accounts.LiabilityAccountId)).Available.Should().Be(2500);
    }

    [Fact]
    public async Task CreateTransaction_InsufficientLiabilityBalance_Returns422()
    {
        AccountSeed accounts = await SeedAccountsAsync();
        object request = new
        {
            idempotencyKey = $"transaction:{Guid.NewGuid()}",
            type = "BILL_PAYMENT",
            entries = new object[]
            {
                new
                {
                    accountId = accounts.LiabilityAccountId,
                    direction = "DEBIT",
                    amount = 1000,
                    currency = "BRL"
                },
                new
                {
                    accountId = accounts.AssetAccountId,
                    direction = "CREDIT",
                    amount = 1000,
                    currency = "BRL"
                }
            }
        };

        HttpResponseMessage response =
            await Client.PostAsJsonAsync("/api/v1/transactions", request);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        string content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("Accounts.InsufficientBalance");
    }

    [Fact]
    public async Task CreateTransaction_InactiveAccount_Returns422()
    {
        AccountSeed accounts = await SeedAccountsAsync(liabilityStatus: AccountStatus.Frozen);
        object request = CreateRequest(
            $"transaction:{Guid.NewGuid()}",
            accounts.AssetAccountId,
            accounts.LiabilityAccountId,
            1000);

        HttpResponseMessage response =
            await Client.PostAsJsonAsync("/api/v1/transactions", request);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        string content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("Accounts.Inactive");
    }

    [Fact]
    public async Task CreateTransaction_AccountNotFound_Returns404()
    {
        AccountSeed accounts = await SeedAccountsAsync();
        object request = CreateRequest(
            $"transaction:{Guid.NewGuid()}",
            Guid.NewGuid(),
            accounts.LiabilityAccountId,
            1000);

        HttpResponseMessage response =
            await Client.PostAsJsonAsync("/api/v1/transactions", request);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        string content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("Accounts.NotFound");
    }

    [Fact]
    public async Task CreateTransaction_WhenEntryCurrencyDoesNotMatchAccount_Returns422()
    {
        AccountSeed accounts = await SeedAccountsAsync();
        object request = new
        {
            idempotencyKey = $"transaction:{Guid.NewGuid()}",
            type = "PIX_IN",
            entries = new object[]
            {
                new
                {
                    accountId = accounts.AssetAccountId,
                    direction = "DEBIT",
                    amount = 1000,
                    currency = "USD"
                },
                new
                {
                    accountId = accounts.LiabilityAccountId,
                    direction = "CREDIT",
                    amount = 1000,
                    currency = "USD"
                }
            }
        };

        HttpResponseMessage response =
            await Client.PostAsJsonAsync("/api/v1/transactions", request);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        string content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("Accounts.CurrencyMismatch");
    }

    [Fact]
    public async Task CreateTransaction_ConcurrentBalanceUpdates_ReturnConflict()
    {
        AccountSeed accounts = await SeedAccountsAsync();
        Task<HttpResponseMessage>[] requests = Enumerable.Range(0, 8)
            .Select(index => Client.PostAsJsonAsync(
                "/api/v1/transactions",
                CreateRequest(
                    $"concurrent:{index}:{Guid.NewGuid()}",
                    accounts.AssetAccountId,
                    accounts.LiabilityAccountId,
                    1000)))
            .ToArray();

        HttpResponseMessage[] responses = await Task.WhenAll(requests);

        responses.Should().Contain(response => response.StatusCode == HttpStatusCode.Created);
        responses.Should().Contain(response => response.StatusCode == HttpStatusCode.Conflict);
        responses.Should().OnlyContain(response =>
            response.StatusCode == HttpStatusCode.Created
            || response.StatusCode == HttpStatusCode.Conflict);
    }

    [Theory]
    [InlineData("UNKNOWN", "DEBIT")]
    [InlineData("PIX_IN", "UNKNOWN")]
    public async Task CreateTransaction_WithInvalidEnumCode_Returns400(
        string type,
        string direction)
    {
        AccountSeed accounts = await SeedAccountsAsync();
        object request = new
        {
            idempotencyKey = $"transaction:{Guid.NewGuid()}",
            type,
            entries = new object[]
            {
                new
                {
                    accountId = accounts.AssetAccountId,
                    direction,
                    amount = 1000,
                    currency = "BRL"
                },
                new
                {
                    accountId = accounts.LiabilityAccountId,
                    direction = "CREDIT",
                    amount = 1000,
                    currency = "BRL"
                }
            }
        };

        HttpResponseMessage response =
            await Client.PostAsJsonAsync("/api/v1/transactions", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private static object CreateRequest(
        string idempotencyKey,
        Guid debitAccountId,
        Guid creditAccountId,
        decimal amount) =>
        new
        {
            idempotencyKey,
            type = "PIX_IN",
            description = "Integration transaction",
            metadata = new
            {
                source = "integration-test"
            },
            entries = new object[]
            {
                new
                {
                    accountId = debitAccountId,
                    direction = "DEBIT",
                    amount,
                    currency = "BRL"
                },
                new
                {
                    accountId = creditAccountId,
                    direction = "CREDIT",
                    amount,
                    currency = "BRL"
                }
            }
        };

    private async Task<AccountSeed> SeedAccountsAsync(
        AccountStatus liabilityStatus = AccountStatus.Active)
    {
        DateTime timestamp = DateTime.UtcNow;
        Account asset = CreateAccount("Asset Account", AccountType.Asset, AccountStatus.Active, timestamp);
        Account liability =
            CreateAccount("Liability Account", AccountType.Liability, liabilityStatus, timestamp);

        await using AsyncServiceScope scope = CreateScope();
        FintechLedgerDbContext dbContext =
            scope.ServiceProvider.GetRequiredService<FintechLedgerDbContext>();

        dbContext.Accounts.AddRange(asset, liability);
        dbContext.Balances.AddRange(
            CreateBalance(asset, timestamp),
            CreateBalance(liability, timestamp));
        await dbContext.SaveChangesAsync();

        return new AccountSeed(asset.Id, liability.Id);
    }

    private static Account CreateAccount(
        string name,
        AccountType type,
        AccountStatus status,
        DateTime timestamp) =>
        new()
        {
            Id = Guid.NewGuid(),
            ExternalId = $"transaction-test:{Guid.NewGuid()}",
            Name = name,
            Type = type,
            Currency = "BRL",
            Status = status,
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

    private async Task<Balance> GetBalanceAsync(Guid accountId)
    {
        await using AsyncServiceScope scope = CreateScope();
        FintechLedgerDbContext dbContext =
            scope.ServiceProvider.GetRequiredService<FintechLedgerDbContext>();

        return await dbContext.Balances
            .AsNoTracking()
            .SingleAsync(balance => balance.AccountId == accountId);
    }

    private async Task<bool> TransactionExistsAsync(string idempotencyKey)
    {
        await using AsyncServiceScope scope = CreateScope();
        FintechLedgerDbContext dbContext =
            scope.ServiceProvider.GetRequiredService<FintechLedgerDbContext>();

        return await dbContext.Transactions
            .AnyAsync(transaction => transaction.IdempotencyKey == idempotencyKey);
    }

    private sealed record AccountSeed(Guid AssetAccountId, Guid LiabilityAccountId);
}
