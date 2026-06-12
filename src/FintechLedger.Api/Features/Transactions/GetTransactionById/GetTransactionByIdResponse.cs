using FintechLedger.Domain.Entities;
using FintechLedger.Domain.Enums;
using LedgerTransaction = FintechLedger.Domain.Entities.Transaction;

namespace FintechLedger.Api.Features.Transactions.GetTransactionById;

public sealed record GetTransactionByIdResponse(
    Guid Id,
    string IdempotencyKey,
    TransactionType Type,
    string? Description,
    TransactionStatus Status,
    Dictionary<string, object>? Metadata,
    IReadOnlyList<GetTransactionByIdEntryResponse> Entries,
    DateTime CreatedAt,
    DateTime? CommittedAt,
    DateTime? VoidedAt)
{
    public static GetTransactionByIdResponse FromTransaction(LedgerTransaction transaction) =>
        new(
            transaction.Id,
            transaction.IdempotencyKey,
            transaction.Type,
            transaction.Description,
            transaction.Status,
            transaction.Metadata,
            transaction.Entries
                .OrderBy(entry => entry.CreatedAt)
                .ThenBy(entry => entry.Id)
                .Select(GetTransactionByIdEntryResponse.FromEntry)
                .ToArray(),
            transaction.CreatedAt,
            transaction.CommittedAt,
            transaction.VoidedAt);
}

public sealed record GetTransactionByIdEntryResponse(
    Guid Id,
    Guid TransactionId,
    Guid AccountId,
    EntryDirection Direction,
    decimal Amount,
    string Currency,
    DateTime CreatedAt)
{
    public static GetTransactionByIdEntryResponse FromEntry(Entry entry) =>
        new(
            entry.Id,
            entry.TransactionId,
            entry.AccountId,
            entry.Direction,
            entry.Amount,
            entry.Currency,
            entry.CreatedAt);
}
