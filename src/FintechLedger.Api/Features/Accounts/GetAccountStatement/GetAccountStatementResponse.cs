using FintechLedger.Domain.Enums;

namespace FintechLedger.Api.Features.Accounts.GetAccountStatement;

public sealed record GetAccountStatementResponse(
    Guid Id,
    Guid TransactionId,
    EntryDirection Direction,
    decimal Amount,
    string Currency,
    TransactionType TransactionType,
    string? Description,
    DateTime CreatedAt);
