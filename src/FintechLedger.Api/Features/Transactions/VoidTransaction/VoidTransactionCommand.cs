using ErrorOr;
using MediatR;

namespace FintechLedger.Api.Features.Transactions.VoidTransaction;

public sealed record VoidTransactionCommand(Guid TransactionId)
    : IRequest<ErrorOr<VoidTransactionResponse>>;
