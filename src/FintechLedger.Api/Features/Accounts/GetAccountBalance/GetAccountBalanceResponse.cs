using FintechLedger.Domain.Entities;

namespace FintechLedger.Api.Features.Accounts.GetAccountBalance;

public sealed record GetAccountBalanceResponse(
    Guid AccountId,
    string Currency,
    long Available,
    long OnHold,
    long TotalDebits,
    long TotalCredits,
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
