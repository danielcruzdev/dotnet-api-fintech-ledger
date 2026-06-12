using System.Text.Json.Serialization;
using FintechLedger.Domain.Entities;
using FintechLedger.Domain.Enums;

namespace FintechLedger.Api.Features.Transactions.CreateTransaction;

public sealed record CreateTransactionResponse(
    Guid Id,
    string IdempotencyKey,
    TransactionType Type,
    string? Description,
    TransactionStatus Status,
    Dictionary<string, object>? Metadata,
    IReadOnlyList<CreateTransactionEntryResponse> Entries,
    DateTime CreatedAt,
    DateTime? CommittedAt,
    DateTime? VoidedAt,
    [property: JsonIgnore] bool IsIdempotent)
{
    public static CreateTransactionResponse FromTransaction(
        Transaction transaction,
        bool isIdempotent) =>
        new(
            transaction.Id,
            transaction.IdempotencyKey,
            transaction.Type,
            transaction.Description,
            transaction.Status,
            transaction.Metadata,
            transaction.Entries
                .Select(CreateTransactionEntryResponse.FromEntry)
                .ToArray(),
            transaction.CreatedAt,
            transaction.CommittedAt,
            transaction.VoidedAt,
            isIdempotent);
}

public sealed record CreateTransactionEntryResponse(
    Guid Id,
    Guid TransactionId,
    Guid AccountId,
    EntryDirection Direction,
    decimal Amount,
    string Currency,
    DateTime CreatedAt)
{
    public static CreateTransactionEntryResponse FromEntry(Entry entry) =>
        new(
            entry.Id,
            entry.TransactionId,
            entry.AccountId,
            entry.Direction,
            entry.Amount,
            entry.Currency,
            entry.CreatedAt);
}
