using ErrorOr;
using MediatR;

namespace FintechLedger.Api.Features.Accounts.GetAccountById;

public sealed record GetAccountByIdQuery(Guid Id)
    : IRequest<ErrorOr<GetAccountByIdResponse>>;
