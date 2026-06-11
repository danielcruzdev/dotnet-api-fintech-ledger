using ErrorOr;
using FintechLedger.Domain.Enums;
using MediatR;

namespace FintechLedger.Api.Features.Accounts.UpdateAccountStatus;

public sealed record UpdateAccountStatusCommand(Guid AccountId, AccountStatus NewStatus)
    : IRequest<ErrorOr<UpdateAccountStatusResponse>>;
