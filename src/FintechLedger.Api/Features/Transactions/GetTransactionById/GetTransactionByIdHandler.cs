using ErrorOr;
using FintechLedger.Api.Database;
using MediatR;
using Microsoft.EntityFrameworkCore;
using LedgerTransaction = FintechLedger.Domain.Entities.Transaction;

namespace FintechLedger.Api.Features.Transactions.GetTransactionById;

public sealed class GetTransactionByIdHandler(FintechLedgerDbContext dbContext)
    : IRequestHandler<GetTransactionByIdQuery, ErrorOr<GetTransactionByIdResponse>>
{
    public async Task<ErrorOr<GetTransactionByIdResponse>> Handle(
        GetTransactionByIdQuery request,
        CancellationToken cancellationToken)
    {
        LedgerTransaction? transaction = await dbContext.Transactions
            .AsNoTracking()
            .Include(transaction => transaction.Entries)
            .SingleOrDefaultAsync(
                transaction => transaction.Id == request.Id,
                cancellationToken);

        return transaction is null
            ? Error.NotFound(
                "Transactions.NotFound",
                $"Transaction '{request.Id}' was not found.")
            : GetTransactionByIdResponse.FromTransaction(transaction);
    }
}
