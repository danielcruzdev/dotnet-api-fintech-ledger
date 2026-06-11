using FintechLedger.Domain.Enums;

namespace FintechLedger.Api.Features.Transactions.ListTransactions;

public sealed record ListTransactionsResponse(
    Guid Id,
    string IdempotencyKey,
    TransactionType Type,
    string? Description,
    TransactionStatus Status,
    Dictionary<string, object>? Metadata,
    DateTime CreatedAt,
    DateTime? CommittedAt,
    DateTime? VoidedAt);
