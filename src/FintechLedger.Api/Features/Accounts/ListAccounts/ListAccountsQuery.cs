using ErrorOr;
using FintechLedger.Api.Common.Pagination;
using FintechLedger.Domain.Enums;
using MediatR;

namespace FintechLedger.Api.Features.Accounts.ListAccounts;

public sealed record ListAccountsQuery(
    AccountType? Type,
    AccountStatus? Status,
    string? Currency,
    PagedRequest Pagination)
    : IRequest<ErrorOr<PagedResponse<ListAccountsResponse>>>;
