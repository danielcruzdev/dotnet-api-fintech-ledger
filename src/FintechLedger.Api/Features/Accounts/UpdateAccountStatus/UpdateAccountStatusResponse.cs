using FintechLedger.Domain.Entities;
using FintechLedger.Domain.Enums;

namespace FintechLedger.Api.Features.Accounts.UpdateAccountStatus;

public sealed record UpdateAccountStatusResponse(
    Guid Id,
    string Name,
    AccountType Type,
    string Currency,
    AccountStatus Status,
    Dictionary<string, object>? Metadata,
    DateTime CreatedAt,
    DateTime UpdatedAt)
{
    public static UpdateAccountStatusResponse FromAccount(Account account) =>
        new(
            account.Id,
            account.Name,
            account.Type,
            account.Currency,
            account.Status,
            account.Metadata,
            account.CreatedAt,
            account.UpdatedAt);
}
