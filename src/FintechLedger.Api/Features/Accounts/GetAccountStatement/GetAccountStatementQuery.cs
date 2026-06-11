using ErrorOr;
using FintechLedger.Api.Common.Pagination;
using MediatR;

namespace FintechLedger.Api.Features.Accounts.GetAccountStatement;

public sealed record GetAccountStatementQuery(
    Guid AccountId,
    DateTime? StartDate,
    DateTime? EndDate,
    PagedRequest Pagination)
    : IRequest<ErrorOr<PagedResponse<GetAccountStatementResponse>>>;
