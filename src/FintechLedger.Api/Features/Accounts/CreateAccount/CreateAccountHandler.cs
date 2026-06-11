using ErrorOr;
using FintechLedger.Api.Database;
using FintechLedger.Domain.Entities;
using FintechLedger.Domain.Enums;
using MediatR;

namespace FintechLedger.Api.Features.Accounts.CreateAccount;

public sealed class CreateAccountHandler(FintechLedgerDbContext dbContext)
    : IRequestHandler<CreateAccountCommand, ErrorOr<CreateAccountResponse>>
{
    public async Task<ErrorOr<CreateAccountResponse>> Handle(
        CreateAccountCommand request,
        CancellationToken cancellationToken)
    {
        Guid accountId = Guid.NewGuid();
        DateTime createdAt = DateTime.UtcNow;

        Account account = new()
        {
            Id = accountId,
            ExternalId = request.ExternalId,
            Name = request.Name,
            Type = request.Type,
            Currency = request.Currency,
            Status = AccountStatus.Active,
            Metadata = request.Metadata,
            CreatedAt = createdAt,
            UpdatedAt = createdAt
        };

        Balance balance = new()
        {
            AccountId = accountId,
            Currency = request.Currency,
            Available = 0,
            OnHold = 0,
            TotalDebits = 0,
            TotalCredits = 0,
            Version = 0,
            UpdatedAt = createdAt
        };

        dbContext.Accounts.Add(account);
        dbContext.Balances.Add(balance);

        await dbContext.SaveChangesAsync(cancellationToken);

        return new CreateAccountResponse(
            account.Id,
            account.Name,
            account.Type,
            account.Currency,
            account.Status,
            account.CreatedAt);
    }
}
