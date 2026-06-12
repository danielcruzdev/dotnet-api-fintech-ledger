using FintechLedger.Domain.Entities;
using FintechLedger.Domain.Enums;
using LedgerTransaction = FintechLedger.Domain.Entities.Transaction;

namespace FintechLedger.Api.Features.Transactions.VoidTransaction;

public sealed record VoidTransactionResponse(
    Guid Id,
    string IdempotencyKey,
    TransactionType Type,
    string? Description,
    TransactionStatus Status,
    IReadOnlyList<VoidTransactionEntryResponse> Entries,
    DateTime CreatedAt,
    DateTime? CommittedAt)
{
    public static VoidTransactionResponse FromTransaction(LedgerTransaction transaction) =>
        new(
            transaction.Id,
            transaction.IdempotencyKey,
            transaction.Type,
            transaction.Description,
            transaction.Status,
            transaction.Entries
                .OrderBy(entry => entry.CreatedAt)
                .ThenBy(entry => entry.Id)
                .Select(VoidTransactionEntryResponse.FromEntry)
                .ToArray(),
            transaction.CreatedAt,
            transaction.CommittedAt);
}

public sealed record VoidTransactionEntryResponse(
    Guid Id,
    Guid TransactionId,
    Guid AccountId,
    EntryDirection Direction,
    decimal Amount,
    string Currency,
    DateTime CreatedAt)
{
    public static VoidTransactionEntryResponse FromEntry(Entry entry) =>
        new(
            entry.Id,
            entry.TransactionId,
            entry.AccountId,
            entry.Direction,
            entry.Amount,
            entry.Currency,
            entry.CreatedAt);
}
