using ErrorOr;
using FintechLedger.Api.Database;
using FintechLedger.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FintechLedger.Api.Features.Accounts.GetAccountBalance;

public sealed class GetAccountBalanceHandler(FintechLedgerDbContext dbContext)
    : IRequestHandler<GetAccountBalanceQuery, ErrorOr<GetAccountBalanceResponse>>
{
    public async Task<ErrorOr<GetAccountBalanceResponse>> Handle(
        GetAccountBalanceQuery request,
        CancellationToken cancellationToken)
    {
        Balance? balance = await dbContext.Balances
            .AsNoTracking()
            .SingleOrDefaultAsync(
                balance => balance.AccountId == request.AccountId,
                cancellationToken);

        return balance is null
            ? Error.NotFound(
                "Accounts.NotFound",
                $"Account '{request.AccountId}' was not found.")
            : GetAccountBalanceResponse.FromBalance(balance);
    }
}
