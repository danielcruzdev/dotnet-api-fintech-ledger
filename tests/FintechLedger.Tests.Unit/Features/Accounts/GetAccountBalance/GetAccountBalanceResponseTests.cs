using FintechLedger.Api.Features.Accounts.GetAccountBalance;
using FintechLedger.Domain.Entities;
using FluentAssertions;

namespace FintechLedger.Tests.Unit.Features.Accounts.GetAccountBalance;

public sealed class GetAccountBalanceResponseTests
{
    [Fact]
    public void FromBalance_MapsAllResponseFields()
    {
        Balance balance = new()
        {
            AccountId = Guid.NewGuid(),
            Currency = "BRL",
            Available = 15000,
            OnHold = 2500,
            TotalDebits = 4000,
            TotalCredits = 19000,
            Version = 3,
            UpdatedAt = DateTime.UtcNow
        };

        GetAccountBalanceResponse response =
            GetAccountBalanceResponse.FromBalance(balance);

        response.AccountId.Should().Be(balance.AccountId);
        response.Currency.Should().Be(balance.Currency);
        response.Available.Should().Be(balance.Available);
        response.OnHold.Should().Be(balance.OnHold);
        response.TotalDebits.Should().Be(balance.TotalDebits);
        response.TotalCredits.Should().Be(balance.TotalCredits);
        response.UpdatedAt.Should().Be(balance.UpdatedAt);
    }
}
