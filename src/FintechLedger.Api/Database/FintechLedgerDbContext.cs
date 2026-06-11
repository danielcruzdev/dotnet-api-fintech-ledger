using FintechLedger.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FintechLedger.Api.Database;

public sealed class FintechLedgerDbContext(DbContextOptions<FintechLedgerDbContext> options)
    : DbContext(options)
{
    public DbSet<Account> Accounts => Set<Account>();

    public DbSet<Transaction> Transactions => Set<Transaction>();

    public DbSet<Entry> Entries => Set<Entry>();

    public DbSet<Balance> Balances => Set<Balance>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FintechLedgerDbContext).Assembly);
    }
}
