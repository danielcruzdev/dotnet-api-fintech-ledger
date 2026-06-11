using ErrorOr;
using FintechLedger.Api.Common.Pagination;
using FintechLedger.Api.Database;
using MediatR;
using Microsoft.EntityFrameworkCore;
using LedgerTransaction = FintechLedger.Domain.Entities.Transaction;

namespace FintechLedger.Api.Features.Transactions.ListTransactions;

public sealed class ListTransactionsHandler(FintechLedgerDbContext dbContext)
    : IRequestHandler<ListTransactionsQuery, ErrorOr<PagedResponse<ListTransactionsResponse>>>
{
    public async Task<ErrorOr<PagedResponse<ListTransactionsResponse>>> Handle(
        ListTransactionsQuery request,
        CancellationToken cancellationToken)
    {
        IQueryable<LedgerTransaction> transactions = dbContext.Transactions.AsNoTracking();

        if (request.Type is not null)
        {
            transactions = transactions.Where(transaction => transaction.Type == request.Type);
        }

        if (request.Status is not null)
        {
            transactions = transactions.Where(transaction => transaction.Status == request.Status);
        }

        if (request.AccountId is not null)
        {
            transactions = transactions.Where(transaction =>
                dbContext.Entries.Any(entry =>
                    entry.TransactionId == transaction.Id
                    && entry.AccountId == request.AccountId));
        }

        if (request.StartDate is not null)
        {
            transactions = transactions.Where(transaction =>
                transaction.CreatedAt >= request.StartDate);
        }

        if (request.EndDate is not null)
        {
            transactions = transactions.Where(transaction =>
                transaction.CreatedAt <= request.EndDate);
        }

        int totalCount = await transactions.CountAsync(cancellationToken);
        long offset = (long)(request.Pagination.Page - 1) * request.Pagination.PageSize;

        List<ListTransactionsResponse> items = offset >= totalCount
            ? []
            : await transactions
                .OrderByDescending(transaction => transaction.CreatedAt)
                .ThenBy(transaction => transaction.Id)
                .Skip((int)offset)
                .Take(request.Pagination.PageSize)
                .Select(transaction => new ListTransactionsResponse(
                    transaction.Id,
                    transaction.IdempotencyKey,
                    transaction.Type,
                    transaction.Description,
                    transaction.Status,
                    transaction.Metadata,
                    transaction.CreatedAt,
                    transaction.CommittedAt,
                    transaction.VoidedAt))
                .ToListAsync(cancellationToken);

        return PagedResponse<ListTransactionsResponse>.Create(
            items,
            request.Pagination.Page,
            request.Pagination.PageSize,
            totalCount);
    }
}
