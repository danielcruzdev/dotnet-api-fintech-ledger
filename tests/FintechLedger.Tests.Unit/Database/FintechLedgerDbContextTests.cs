using FintechLedger.Api.Database;
using FintechLedger.Domain.Entities;
using FintechLedger.Domain.Enums;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace FintechLedger.Tests.Unit.Database;

public sealed class FintechLedgerDbContextTests
{
    [Fact]
    public void Model_ShouldApplyLedgerDatabaseConfiguration()
    {
        DbContextOptions<FintechLedgerDbContext> options =
            new DbContextOptionsBuilder<FintechLedgerDbContext>()
                .UseNpgsql("Host=localhost;Database=fintechledger;Username=postgres;Password=postgres")
                .Options;

        using FintechLedgerDbContext context = new(options);

        IModel model = context.GetService<IDesignTimeModel>().Model;

        model.FindEntityType(typeof(Account))!.GetTableName().Should().Be("accounts");
        model.FindEntityType(typeof(Transaction))!.GetTableName().Should().Be("transactions");
        model.FindEntityType(typeof(Entry))!.GetTableName().Should().Be("entries");
        model.FindEntityType(typeof(Balance))!.GetTableName().Should().Be("balances");

        IEntityType account = model.FindEntityType(typeof(Account))!;
        account.FindProperty(nameof(Account.Metadata))!.GetColumnType().Should().Be("jsonb");
        account.FindProperty(nameof(Account.CreatedAt))!.GetColumnType().Should().Be("timestamptz");
        account.FindProperty(nameof(Account.Type))!
            .GetValueConverter()!
            .ConvertToProvider(AccountType.Asset)
            .Should()
            .Be("ASSET");

        IEntityType entry = model.FindEntityType(typeof(Entry))!;
        entry.FindProperty(nameof(Entry.Amount))!.GetColumnType().Should().Be("numeric(21,2)");
        entry.GetCheckConstraints()
            .Should()
            .ContainSingle(constraint => constraint.Name == "ck_entries_amount_positive");

        IEntityType transaction = model.FindEntityType(typeof(Transaction))!;
        transaction.FindProperty(nameof(Transaction.Type))!
            .GetValueConverter()!
            .ConvertToProvider(TransactionType.PixIn)
            .Should()
            .Be("PIX_IN");

        IEntityType balance = model.FindEntityType(typeof(Balance))!;
        balance.FindProperty(nameof(Balance.Available))!.GetColumnType().Should().Be("numeric(21,2)");
        balance.FindProperty(nameof(Balance.OnHold))!.GetColumnType().Should().Be("numeric(21,2)");
        balance.FindProperty(nameof(Balance.TotalDebits))!.GetColumnType().Should().Be("numeric(21,2)");
        balance.FindProperty(nameof(Balance.TotalCredits))!.GetColumnType().Should().Be("numeric(21,2)");
        balance.FindProperty(nameof(Balance.Version))!.IsConcurrencyToken.Should().BeTrue();

        model.GetEntityTypes()
            .SelectMany(entity => entity.GetIndexes())
            .Select(index => index.GetDatabaseName())
            .Should()
            .Contain(
                "ix_accounts_external_id",
                "ix_accounts_type_status",
                "ix_transactions_idempotency_key",
                "ix_transactions_type_status",
                "ix_transactions_created_at",
                "ix_entries_transaction_id",
                "ix_entries_account_id_created_at");

        account.GetSeedData()
            .Select(seed => seed[nameof(Account.ExternalId)])
            .Should()
            .BeEquivalentTo(["asset:settlement_bank", "revenue:fees", "expense:refunds"]);

        balance.GetSeedData()
            .Should()
            .HaveCount(3)
            .And.AllSatisfy(seed =>
            {
                seed[nameof(Balance.Currency)].Should().Be("BRL");
                seed[nameof(Balance.Available)].Should().Be(0m);
                seed[nameof(Balance.OnHold)].Should().Be(0m);
                seed[nameof(Balance.TotalDebits)].Should().Be(0m);
                seed[nameof(Balance.TotalCredits)].Should().Be(0m);
                seed[nameof(Balance.Version)].Should().Be(0L);
            });
    }
}
