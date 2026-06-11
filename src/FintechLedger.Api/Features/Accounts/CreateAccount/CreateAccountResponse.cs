using FintechLedger.Domain.Enums;

namespace FintechLedger.Api.Features.Accounts.CreateAccount;

public sealed record CreateAccountResponse(
    Guid Id,
    string Name,
    AccountType Type,
    string Currency,
    AccountStatus Status,
    DateTime CreatedAt);
