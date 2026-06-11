using ErrorOr;
using FintechLedger.Api.Common.Pagination;
using FintechLedger.Api.Database;
using FintechLedger.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FintechLedger.Api.Features.Accounts.GetAccountStatement;

public sealed class GetAccountStatementHandler(FintechLedgerDbContext dbContext)
    : IRequestHandler<
        GetAccountStatementQuery,
        ErrorOr<PagedResponse<GetAccountStatementResponse>>>
{
    public async Task<ErrorOr<PagedResponse<GetAccountStatementResponse>>> Handle(
        GetAccountStatementQuery request,
        CancellationToken cancellationToken)
    {
        bool accountExists = await dbContext.Accounts
            .AsNoTracking()
            .AnyAsync(account => account.Id == request.AccountId, cancellationToken);

        if (!accountExists)
        {
            return Error.NotFound(
                "Accounts.NotFound",
                $"Account '{request.AccountId}' was not found.");
        }

        IQueryable<Entry> entries = dbContext.Entries
            .AsNoTracking()
            .Where(entry => entry.AccountId == request.AccountId);

        if (request.StartDate is not null)
        {
            entries = entries.Where(entry => entry.CreatedAt >= request.StartDate);
        }

        if (request.EndDate is not null)
        {
            entries = entries.Where(entry => entry.CreatedAt <= request.EndDate);
        }

        int totalCount = await entries.CountAsync(cancellationToken);
        long offset = (long)(request.Pagination.Page - 1) * request.Pagination.PageSize;

        List<GetAccountStatementResponse> items = offset >= totalCount
            ? []
            : await (
                from entry in entries
                join transaction in dbContext.Transactions.AsNoTracking()
                    on entry.TransactionId equals transaction.Id
                orderby entry.CreatedAt descending, entry.Id
                select new GetAccountStatementResponse(
                    entry.Id,
                    entry.TransactionId,
                    entry.Direction,
                    entry.Amount,
                    entry.Currency,
                    transaction.Type,
                    transaction.Description,
                    entry.CreatedAt))
                .Skip((int)offset)
                .Take(request.Pagination.PageSize)
                .ToListAsync(cancellationToken);

        return PagedResponse<GetAccountStatementResponse>.Create(
            items,
            request.Pagination.Page,
            request.Pagination.PageSize,
            totalCount);
    }
}
