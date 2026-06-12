using FintechLedger.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FintechLedger.Api.Database.Configurations;

public sealed class BalanceConfiguration : IEntityTypeConfiguration<Balance>
{
    public void Configure(EntityTypeBuilder<Balance> builder)
    {
        builder.ToTable("balances");

        builder.HasKey(balance => balance.AccountId);

        builder.Property(balance => balance.AccountId)
            .HasColumnName("account_id");

        builder.Property(balance => balance.Currency)
            .HasColumnName("currency")
            .HasMaxLength(3)
            .IsRequired();

        builder.Property(balance => balance.Available)
            .HasColumnName("available")
            .HasPrecision(21, 2)
            .IsRequired();

        builder.Property(balance => balance.OnHold)
            .HasColumnName("on_hold")
            .HasPrecision(21, 2)
            .IsRequired();

        builder.Property(balance => balance.TotalDebits)
            .HasColumnName("total_debits")
            .HasPrecision(21, 2)
            .IsRequired();

        builder.Property(balance => balance.TotalCredits)
            .HasColumnName("total_credits")
            .HasPrecision(21, 2)
            .IsRequired();

        builder.Property(balance => balance.Version)
            .HasColumnName("version")
            .IsConcurrencyToken()
            .IsRequired();

        builder.Property(balance => balance.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.HasOne<Account>()
            .WithOne()
            .HasForeignKey<Balance>(balance => balance.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasData(
            CreateZeroBalance(LedgerSeedData.SettlementBankAccountId),
            CreateZeroBalance(LedgerSeedData.FeesRevenueAccountId),
            CreateZeroBalance(LedgerSeedData.RefundsExpenseAccountId));
    }

    private static Balance CreateZeroBalance(Guid accountId) =>
        new()
        {
            AccountId = accountId,
            Currency = "BRL",
            Available = 0,
            OnHold = 0,
            TotalDebits = 0,
            TotalCredits = 0,
            Version = 0,
            UpdatedAt = LedgerSeedData.CreatedAt
        };
}
