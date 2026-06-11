using ErrorOr;
using MediatR;

namespace FintechLedger.Api.Features.Transactions.GetTransactionById;

public sealed record GetTransactionByIdQuery(Guid Id)
    : IRequest<ErrorOr<GetTransactionByIdResponse>>;
