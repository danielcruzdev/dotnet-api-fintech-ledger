using FintechLedger.Domain.Entities;

namespace FintechLedger.Api.Features.Accounts.GetAccountBalance;

public sealed record GetAccountBalanceResponse(
    Guid AccountId,
    string Currency,
    decimal Available,
    decimal OnHold,
    decimal TotalDebits,
    decimal TotalCredits,
    DateTime UpdatedAt)
{
    public static GetAccountBalanceResponse FromBalance(Balance balance) =>
        new(
            balance.AccountId,
            balance.Currency,
            balance.Available,
            balance.OnHold,
            balance.TotalDebits,
            balance.TotalCredits,
            balance.UpdatedAt);
}
