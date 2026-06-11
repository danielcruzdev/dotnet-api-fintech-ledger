using ErrorOr;
using FintechLedger.Api.Database;
using FintechLedger.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FintechLedger.Api.Features.Accounts.GetAccountById;

public sealed class GetAccountByIdHandler(FintechLedgerDbContext dbContext)
    : IRequestHandler<GetAccountByIdQuery, ErrorOr<GetAccountByIdResponse>>
{
    public async Task<ErrorOr<GetAccountByIdResponse>> Handle(
        GetAccountByIdQuery request,
        CancellationToken cancellationToken)
    {
        Account? account = await dbContext.Accounts
            .AsNoTracking()
            .SingleOrDefaultAsync(account => account.Id == request.Id, cancellationToken);

        return account is null
            ? Error.NotFound("Accounts.NotFound", $"Account '{request.Id}' was not found.")
            : GetAccountByIdResponse.FromAccount(account);
    }
}
