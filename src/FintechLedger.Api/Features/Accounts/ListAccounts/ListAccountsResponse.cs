using FintechLedger.Domain.Enums;

namespace FintechLedger.Api.Features.Accounts.ListAccounts;

public sealed record ListAccountsResponse(
    Guid Id,
    string Name,
    AccountType Type,
    string Currency,
    AccountStatus Status,
    Dictionary<string, object>? Metadata,
    DateTime CreatedAt,
    DateTime UpdatedAt);
