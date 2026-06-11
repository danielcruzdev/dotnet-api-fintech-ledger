using ErrorOr;
using FintechLedger.Api.Common.Pagination;
using FintechLedger.Api.Database;
using FintechLedger.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FintechLedger.Api.Features.Accounts.ListAccounts;

public sealed class ListAccountsHandler(FintechLedgerDbContext dbContext)
    : IRequestHandler<ListAccountsQuery, ErrorOr<PagedResponse<ListAccountsResponse>>>
{
    public async Task<ErrorOr<PagedResponse<ListAccountsResponse>>> Handle(
        ListAccountsQuery request,
        CancellationToken cancellationToken)
    {
        IQueryable<Account> accounts = dbContext.Accounts.AsNoTracking();

        if (request.Type is not null)
        {
            accounts = accounts.Where(account => account.Type == request.Type);
        }

        if (request.Status is not null)
        {
            accounts = accounts.Where(account => account.Status == request.Status);
        }

        if (request.Currency is not null)
        {
            accounts = accounts.Where(account => account.Currency == request.Currency);
        }

        int totalCount = await accounts.CountAsync(cancellationToken);
        long offset = (long)(request.Pagination.Page - 1) * request.Pagination.PageSize;

        List<ListAccountsResponse> items = offset >= totalCount
            ? []
            : await accounts
                .OrderByDescending(account => account.CreatedAt)
                .ThenBy(account => account.Id)
                .Skip((int)offset)
                .Take(request.Pagination.PageSize)
                .Select(account => new ListAccountsResponse(
                    account.Id,
                    account.Name,
                    account.Type,
                    account.Currency,
                    account.Status,
                    account.Metadata,
                    account.CreatedAt,
                    account.UpdatedAt))
                .ToListAsync(cancellationToken);

        return PagedResponse<ListAccountsResponse>.Create(
            items,
            request.Pagination.Page,
            request.Pagination.PageSize,
            totalCount);
    }
}
