using FintechLedger.Domain.Entities;
using FintechLedger.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FintechLedger.Api.Database.Configurations;

public sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("accounts");

        builder.HasKey(account => account.Id);

        builder.Property(account => account.Id)
            .HasColumnName("id");

        builder.Property(account => account.ExternalId)
            .HasColumnName("external_id")
            .HasMaxLength(256);

        builder.Property(account => account.Name)
            .HasColumnName("name")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(account => account.Type)
            .HasColumnName("type")
            .HasConversion(new EnumCodeConverter<AccountType>())
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(account => account.Currency)
            .HasColumnName("currency")
            .HasMaxLength(3)
            .IsRequired();

        builder.Property(account => account.Status)
            .HasColumnName("status")
            .HasConversion(new EnumCodeConverter<AccountStatus>())
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(account => account.Metadata)
            .HasColumnName("metadata")
            .HasColumnType("jsonb");

        builder.Property(account => account.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.Property(account => account.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.HasIndex(account => account.ExternalId, "ix_accounts_external_id")
            .IsUnique();

        builder.HasIndex(account => new { account.Type, account.Status }, "ix_accounts_type_status");

        builder.HasData(
            new Account
            {
                Id = LedgerSeedData.SettlementBankAccountId,
                ExternalId = "asset:settlement_bank",
                Name = "Settlement Bank",
                Type = AccountType.Asset,
                Currency = "BRL",
                Status = AccountStatus.Active,
                CreatedAt = LedgerSeedData.CreatedAt,
                UpdatedAt = LedgerSeedData.CreatedAt
            },
            new Account
            {
                Id = LedgerSeedData.FeesRevenueAccountId,
                ExternalId = "revenue:fees",
                Name = "Fees Revenue",
                Type = AccountType.Revenue,
                Currency = "BRL",
                Status = AccountStatus.Active,
                CreatedAt = LedgerSeedData.CreatedAt,
                UpdatedAt = LedgerSeedData.CreatedAt
            },
            new Account
            {
                Id = LedgerSeedData.RefundsExpenseAccountId,
                ExternalId = "expense:refunds",
                Name = "Refunds Expense",
                Type = AccountType.Expense,
                Currency = "BRL",
                Status = AccountStatus.Active,
                CreatedAt = LedgerSeedData.CreatedAt,
                UpdatedAt = LedgerSeedData.CreatedAt
            });
    }
}
