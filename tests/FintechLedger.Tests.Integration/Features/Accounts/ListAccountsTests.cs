using System.Net;
using System.Net.Http.Json;
using FintechLedger.Api.Common.Pagination;
using FintechLedger.Api.Database;
using FintechLedger.Api.Features.Accounts.ListAccounts;
using FintechLedger.Domain.Entities;
using FintechLedger.Domain.Enums;
using FintechLedger.Tests.Integration.Fixtures;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace FintechLedger.Tests.Integration.Features.Accounts;

public sealed class ListAccountsTests(IntegrationTestFixture fixture)
    : IntegrationTest(fixture)
{
    [Fact]
    public async Task ListAccounts_WithFilters_ReturnsFilteredResults()
    {
        Account matchingAccount = CreateAccount(
            "Filtered Liability",
            AccountType.Liability,
            AccountStatus.Active,
            "USD",
            DateTime.UtcNow);
        Account differentType = CreateAccount(
            "Filtered Asset",
            AccountType.Asset,
            AccountStatus.Active,
            "USD",
            DateTime.UtcNow.AddMinutes(-1));
        Account differentStatus = CreateAccount(
            "Filtered Frozen",
            AccountType.Liability,
            AccountStatus.Frozen,
            "USD",
            DateTime.UtcNow.AddMinutes(-2));

        await SeedAccountsAsync(matchingAccount, differentType, differentStatus);

        HttpResponseMessage response = await Client.GetAsync(
            "/api/v1/accounts?type=LIABILITY&status=ACTIVE&currency=USD");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        PagedResponse<ListAccountsResponse>? content =
            await response.Content.ReadFromJsonAsync<PagedResponse<ListAccountsResponse>>();

        content.Should().NotBeNull();
        content!.Items.Should().ContainSingle();
        content.Items[0].Id.Should().Be(matchingAccount.Id);
        content.TotalCount.Should().Be(1);
        content.TotalPages.Should().Be(1);
    }

    [Fact]
    public async Task ListAccounts_WithPagination_ReturnsRequestedPageOrderedByCreatedAt()
    {
        DateTime timestamp = DateTime.UtcNow;
        Account oldest = CreateAccount(
            "Oldest EUR",
            AccountType.Asset,
            AccountStatus.Active,
            "EUR",
            timestamp.AddMinutes(-2));
        Account middle = CreateAccount(
            "Middle EUR",
            AccountType.Asset,
            AccountStatus.Active,
            "EUR",
            timestamp.AddMinutes(-1));
        Account newest = CreateAccount(
            "Newest EUR",
            AccountType.Asset,
            AccountStatus.Active,
            "EUR",
            timestamp);

        await SeedAccountsAsync(oldest, middle, newest);

        HttpResponseMessage response =
            await Client.GetAsync("/api/v1/accounts?currency=EUR&page=2&pageSize=2");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        PagedResponse<ListAccountsResponse>? content =
            await response.Content.ReadFromJsonAsync<PagedResponse<ListAccountsResponse>>();

        content.Should().NotBeNull();
        content!.Items.Should().ContainSingle();
        content.Items[0].Id.Should().Be(oldest.Id);
        content.Page.Should().Be(2);
        content.PageSize.Should().Be(2);
        content.TotalCount.Should().Be(3);
        content.TotalPages.Should().Be(2);
    }

    [Fact]
    public async Task ListAccounts_WithoutPaginationParameters_UsesDefaults()
    {
        HttpResponseMessage response = await Client.GetAsync("/api/v1/accounts");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        PagedResponse<ListAccountsResponse>? content =
            await response.Content.ReadFromJsonAsync<PagedResponse<ListAccountsResponse>>();

        content.Should().NotBeNull();
        content!.Page.Should().Be(1);
        content.PageSize.Should().Be(20);
    }

    [Theory]
    [InlineData("/api/v1/accounts?type=0")]
    [InlineData("/api/v1/accounts?status=unknown")]
    [InlineData("/api/v1/accounts?currency=brl")]
    [InlineData("/api/v1/accounts?page=0")]
    [InlineData("/api/v1/accounts?page=invalid")]
    [InlineData("/api/v1/accounts?pageSize=101")]
    public async Task ListAccounts_WithInvalidQuery_Returns400(string uri)
    {
        HttpResponseMessage response = await Client.GetAsync(uri);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private static Account CreateAccount(
        string name,
        AccountType type,
        AccountStatus status,
        string currency,
        DateTime timestamp) =>
        new()
        {
            Id = Guid.NewGuid(),
            ExternalId = $"test:{Guid.NewGuid()}",
            Name = name,
            Type = type,
            Currency = currency,
            Status = status,
            CreatedAt = timestamp,
            UpdatedAt = timestamp
        };

    private async Task SeedAccountsAsync(params Account[] accounts)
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
        await dbContext.SaveChangesAsync();
    }
}
