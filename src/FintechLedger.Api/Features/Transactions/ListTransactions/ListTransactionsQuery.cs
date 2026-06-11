using ErrorOr;
using FintechLedger.Api.Common.Pagination;
using FintechLedger.Domain.Enums;
using MediatR;

namespace FintechLedger.Api.Features.Transactions.ListTransactions;

public sealed record ListTransactionsQuery(
    TransactionType? Type,
    TransactionStatus? Status,
    Guid? AccountId,
    DateTime? StartDate,
    DateTime? EndDate,
    PagedRequest Pagination)
    : IRequest<ErrorOr<PagedResponse<ListTransactionsResponse>>>;
