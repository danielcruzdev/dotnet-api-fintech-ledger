using System.Data;
using ErrorOr;
using FintechLedger.Api.Database;
using FintechLedger.Domain.Entities;
using FintechLedger.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using LedgerTransaction = FintechLedger.Domain.Entities.Transaction;

namespace FintechLedger.Api.Features.Transactions.CreateTransaction;

public sealed class CreateTransactionHandler(FintechLedgerDbContext dbContext)
    : IRequestHandler<CreateTransactionCommand, ErrorOr<CreateTransactionResponse>>
{
    public async Task<ErrorOr<CreateTransactionResponse>> Handle(
        CreateTransactionCommand request,
        CancellationToken cancellationToken)
    {
        await using IDbContextTransaction dbTransaction =
            await dbContext.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

        await dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtext({request.IdempotencyKey}))",
            cancellationToken);

        LedgerTransaction? existingTransaction = await dbContext.Transactions
            .AsNoTracking()
            .Include(transaction => transaction.Entries)
            .SingleOrDefaultAsync(
                transaction => transaction.IdempotencyKey == request.IdempotencyKey,
                cancellationToken);

        if (existingTransaction is not null)
        {
            await dbTransaction.CommitAsync(cancellationToken);

            return CreateTransactionResponse.FromTransaction(
                existingTransaction,
                isIdempotent: true);
        }

        Guid[] accountIds = request.Entries
            .Select(entry => entry.AccountId)
            .Distinct()
            .ToArray();

        Dictionary<Guid, Account> accounts = await dbContext.Accounts
            .AsNoTracking()
            .Where(account => accountIds.Contains(account.Id))
            .ToDictionaryAsync(account => account.Id, cancellationToken);

        Guid? missingAccountId = accountIds
            .Where(accountId => !accounts.ContainsKey(accountId))
            .Select(accountId => (Guid?)accountId)
            .FirstOrDefault();

        if (missingAccountId is not null)
        {
            return Error.NotFound(
                "Accounts.NotFound",
                $"Account '{missingAccountId}' was not found.");
        }

        Account? inactiveAccount = accounts.Values
            .FirstOrDefault(account => account.Status != AccountStatus.Active);

        if (inactiveAccount is not null)
        {
            return Error.Failure(
                "Accounts.Inactive",
                $"Account '{inactiveAccount.Id}' must be ACTIVE to create transactions.");
        }

        CreateTransactionEntryCommand? currencyMismatch = request.Entries
            .FirstOrDefault(entry => accounts[entry.AccountId].Currency != entry.Currency);

        if (currencyMismatch is not null)
        {
            return Error.Failure(
                "Accounts.CurrencyMismatch",
                $"Entry currency does not match account '{currencyMismatch.AccountId}' currency.");
        }

        Dictionary<Guid, Balance> balances = await dbContext.Balances
            .AsNoTracking()
            .Where(balance => accountIds.Contains(balance.AccountId))
            .ToDictionaryAsync(balance => balance.AccountId, cancellationToken);

        Guid? missingBalanceAccountId = accountIds
            .Where(accountId => !balances.ContainsKey(accountId))
            .Select(accountId => (Guid?)accountId)
            .FirstOrDefault();

        if (missingBalanceAccountId is not null)
        {
            return Error.Failure(
                "Accounts.BalanceNotFound",
                $"Balance for account '{missingBalanceAccountId}' was not found.");
        }

        Dictionary<Guid, BalanceMutation> mutations = request.Entries
            .GroupBy(entry => entry.AccountId)
            .ToDictionary(
                group => group.Key,
                group => CreateMutation(accounts[group.Key].Type, group));

        Guid? insufficientBalanceAccountId = mutations
            .Where(pair => accounts[pair.Key].Type == AccountType.Liability)
            .Where(pair => balances[pair.Key].Available + pair.Value.AvailableDelta < 0)
            .Select(pair => (Guid?)pair.Key)
            .FirstOrDefault();

        if (insufficientBalanceAccountId is not null)
        {
            return Error.Failure(
                "Accounts.InsufficientBalance",
                $"Account '{insufficientBalanceAccountId}' has insufficient available balance.");
        }

        DateTime committedAt = DateTime.UtcNow;
        Guid transactionId = Guid.NewGuid();
        List<Entry> entries = request.Entries
            .Select(entry => new Entry
            {
                Id = Guid.NewGuid(),
                TransactionId = transactionId,
                AccountId = entry.AccountId,
                Direction = entry.Direction,
                Amount = entry.Amount,
                Currency = entry.Currency,
                CreatedAt = committedAt
            })
            .ToList();

        LedgerTransaction transaction = new()
        {
            Id = transactionId,
            IdempotencyKey = request.IdempotencyKey,
            Type = request.Type,
            Description = request.Description,
            Status = TransactionStatus.Committed,
            Metadata = request.Metadata,
            Entries = entries,
            CreatedAt = committedAt,
            CommittedAt = committedAt
        };

        foreach ((Guid accountId, BalanceMutation mutation) in mutations.OrderBy(pair => pair.Key))
        {
            Balance balance = balances[accountId];

            int affectedRows = await dbContext.Balances
                .Where(current =>
                    current.AccountId == accountId
                    && current.Version == balance.Version)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(
                            current => current.Available,
                            current => current.Available + mutation.AvailableDelta)
                        .SetProperty(
                            current => current.TotalDebits,
                            current => current.TotalDebits + mutation.TotalDebits)
                        .SetProperty(
                            current => current.TotalCredits,
                            current => current.TotalCredits + mutation.TotalCredits)
                        .SetProperty(current => current.Version, current => current.Version + 1)
                        .SetProperty(current => current.UpdatedAt, committedAt),
                    cancellationToken);

            if (affectedRows == 0)
            {
                return Error.Conflict(
                    "Balances.ConcurrencyConflict",
                    $"Balance for account '{accountId}' was modified concurrently.");
            }
        }

        dbContext.Transactions.Add(transaction);
        await dbContext.SaveChangesAsync(cancellationToken);
        await dbTransaction.CommitAsync(cancellationToken);

        return CreateTransactionResponse.FromTransaction(transaction, isIdempotent: false);
    }

    private static BalanceMutation CreateMutation(
        AccountType accountType,
        IEnumerable<CreateTransactionEntryCommand> entries)
    {
        decimal totalDebits = entries
            .Where(entry => entry.Direction == EntryDirection.Debit)
            .Sum(entry => entry.Amount);
        decimal totalCredits = entries
            .Where(entry => entry.Direction == EntryDirection.Credit)
            .Sum(entry => entry.Amount);
        decimal availableDelta = accountType is AccountType.Asset or AccountType.Expense
            ? totalDebits - totalCredits
            : totalCredits - totalDebits;

        return new BalanceMutation(availableDelta, totalDebits, totalCredits);
    }

    private sealed record BalanceMutation(
        decimal AvailableDelta,
        decimal TotalDebits,
        decimal TotalCredits);
}
