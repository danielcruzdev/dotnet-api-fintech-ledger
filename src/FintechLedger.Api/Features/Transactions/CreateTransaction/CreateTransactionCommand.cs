using ErrorOr;
using FintechLedger.Domain.Enums;
using MediatR;

namespace FintechLedger.Api.Features.Transactions.CreateTransaction;

public sealed record CreateTransactionCommand(
    string IdempotencyKey,
    TransactionType Type,
    string? Description,
    Dictionary<string, object>? Metadata,
    IReadOnlyList<CreateTransactionEntryCommand> Entries)
    : IRequest<ErrorOr<CreateTransactionResponse>>;

public sealed record CreateTransactionEntryCommand(
    Guid AccountId,
    EntryDirection Direction,
    decimal Amount,
    string Currency);
