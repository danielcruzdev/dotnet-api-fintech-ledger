using ErrorOr;
using FintechLedger.Api.Database;
using FintechLedger.Domain.Entities;
using FintechLedger.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FintechLedger.Api.Features.Accounts.UpdateAccountStatus;

public sealed class UpdateAccountStatusHandler(FintechLedgerDbContext dbContext)
    : IRequestHandler<UpdateAccountStatusCommand, ErrorOr<UpdateAccountStatusResponse>>
{
    public async Task<ErrorOr<UpdateAccountStatusResponse>> Handle(
        UpdateAccountStatusCommand request,
        CancellationToken cancellationToken)
    {
        Account? account = await dbContext.Accounts
            .SingleOrDefaultAsync(
                account => account.Id == request.AccountId,
                cancellationToken);

        if (account is null)
        {
            return Error.NotFound(
                "Accounts.NotFound",
                $"Account '{request.AccountId}' was not found.");
        }

        if (!IsValidTransition(account.Status, request.NewStatus))
        {
            return Error.Failure(
                "Accounts.InvalidStatusTransition",
                $"Account status cannot transition from {account.Status} to {request.NewStatus}.");
        }

        if (request.NewStatus == AccountStatus.Closed)
        {
            Balance? balance = await dbContext.Balances
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    balance => balance.AccountId == request.AccountId,
                    cancellationToken);

            if (balance is null)
            {
                return Error.Failure(
                    "Accounts.BalanceNotFound",
                    $"Balance for account '{request.AccountId}' was not found.");
            }

            if (balance.Available != 0 || balance.OnHold != 0)
            {
                return Error.Failure(
                    "Accounts.NonZeroBalance",
                    "Account cannot be closed while available or on-hold balance is non-zero.");
            }
        }

        account.Status = request.NewStatus;
        account.UpdatedAt = DateTime.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);

        return UpdateAccountStatusResponse.FromAccount(account);
    }

    private static bool IsValidTransition(AccountStatus currentStatus, AccountStatus newStatus) =>
        (currentStatus, newStatus) switch
        {
            (AccountStatus.Active, AccountStatus.Frozen) => true,
            (AccountStatus.Active, AccountStatus.Closed) => true,
            (AccountStatus.Frozen, AccountStatus.Active) => true,
            (AccountStatus.Frozen, AccountStatus.Closed) => true,
            _ => false
        };
}
