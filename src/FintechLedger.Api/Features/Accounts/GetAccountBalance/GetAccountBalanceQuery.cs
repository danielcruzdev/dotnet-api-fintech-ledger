using ErrorOr;
using MediatR;

namespace FintechLedger.Api.Features.Accounts.GetAccountBalance;

public sealed record GetAccountBalanceQuery(Guid AccountId)
    : IRequest<ErrorOr<GetAccountBalanceResponse>>;
