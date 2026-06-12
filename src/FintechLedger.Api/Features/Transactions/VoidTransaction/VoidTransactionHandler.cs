using System.Data;
using ErrorOr;
using FintechLedger.Api.Database;
using FintechLedger.Domain.Entities;
using FintechLedger.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using LedgerTransaction = FintechLedger.Domain.Entities.Transaction;

namespace FintechLedger.Api.Features.Transactions.VoidTransaction;

public sealed class VoidTransactionHandler(FintechLedgerDbContext dbContext)
    : IRequestHandler<VoidTransactionCommand, ErrorOr<VoidTransactionResponse>>
{
    public async Task<ErrorOr<VoidTransactionResponse>> Handle(
        VoidTransactionCommand request,
        CancellationToken cancellationToken)
    {
        await using IDbContextTransaction dbTransaction =
            await dbContext.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

        string transactionId = request.TransactionId.ToString();
        await dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtext({transactionId}))",
            cancellationToken);

        LedgerTransaction? original = await dbContext.Transactions
            .Include(transaction => transaction.Entries)
            .SingleOrDefaultAsync(
                transaction => transaction.Id == request.TransactionId,
                cancellationToken);

        if (original is null)
        {
            return Error.NotFound(
                "Transactions.NotFound",
                $"Transaction '{request.TransactionId}' was not found.");
        }

        if (original.Status == TransactionStatus.Voided)
        {
            return Error.Conflict(
                "Transactions.AlreadyVoided",
                $"Transaction '{request.TransactionId}' has already been voided.");
        }

        Guid[] accountIds = original.Entries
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

        Dictionary<Guid, BalanceMutation> mutations = original.Entries
            .GroupBy(entry => entry.AccountId)
            .ToDictionary(
                group => group.Key,
                group => CreateReversalMutation(accounts[group.Key].Type, group));

        Guid? insufficientBalanceAccountId = mutations
            .Where(pair => accounts[pair.Key].Type == AccountType.Liability)
            .Where(pair => balances[pair.Key].Available + pair.Value.AvailableDelta < 0)
            .Select(pair => (Guid?)pair.Key)
            .FirstOrDefault();

        if (insufficientBalanceAccountId is not null)
        {
            return Error.Failure(
                "Accounts.InsufficientBalanceForReversal",
                $"Account '{insufficientBalanceAccountId}' has insufficient available balance for reversal.");
        }

        DateTime voidedAt = DateTime.UtcNow;
        Guid reversalId = Guid.NewGuid();
        List<Entry> reversalEntries = original.Entries
            .Select(entry => new Entry
            {
                Id = Guid.NewGuid(),
                TransactionId = reversalId,
                AccountId = entry.AccountId,
                Direction = Invert(entry.Direction),
                Amount = entry.Amount,
                Currency = entry.Currency,
                CreatedAt = voidedAt
            })
            .ToList();

        LedgerTransaction reversal = new()
        {
            Id = reversalId,
            IdempotencyKey = $"reversal:{original.Id}",
            Type = TransactionType.Adjustment,
            Description = $"Reversal of {original.Id}",
            Status = TransactionStatus.Committed,
            Entries = reversalEntries,
            CreatedAt = voidedAt,
            CommittedAt = voidedAt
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
                        .SetProperty(current => current.UpdatedAt, voidedAt),
                    cancellationToken);

            if (affectedRows == 0)
            {
                return Error.Conflict(
                    "Balances.ConcurrencyConflict",
                    $"Balance for account '{accountId}' was modified concurrently.");
            }
        }

        original.Status = TransactionStatus.Voided;
        original.VoidedAt = voidedAt;

        dbContext.Transactions.Add(reversal);
        await dbContext.SaveChangesAsync(cancellationToken);
        await dbTransaction.CommitAsync(cancellationToken);

        return VoidTransactionResponse.FromTransaction(reversal);
    }

    private static BalanceMutation CreateReversalMutation(
        AccountType accountType,
        IEnumerable<Entry> originalEntries)
    {
        decimal reversalDebits = originalEntries
            .Where(entry => entry.Direction == EntryDirection.Credit)
            .Sum(entry => entry.Amount);
        decimal reversalCredits = originalEntries
            .Where(entry => entry.Direction == EntryDirection.Debit)
            .Sum(entry => entry.Amount);
        decimal availableDelta = accountType is AccountType.Asset or AccountType.Expense
            ? reversalDebits - reversalCredits
            : reversalCredits - reversalDebits;

        return new BalanceMutation(availableDelta, reversalDebits, reversalCredits);
    }

    private static EntryDirection Invert(EntryDirection direction) =>
        direction == EntryDirection.Debit
            ? EntryDirection.Credit
            : EntryDirection.Debit;

    private sealed record BalanceMutation(
        decimal AvailableDelta,
        decimal TotalDebits,
        decimal TotalCredits);
}
