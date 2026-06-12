using FintechLedger.Domain.Entities;
using FintechLedger.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FintechLedger.Api.Database.Configurations;

public sealed class EntryConfiguration : IEntityTypeConfiguration<Entry>
{
    public void Configure(EntityTypeBuilder<Entry> builder)
    {
        builder.ToTable(
            "entries",
            tableBuilder => tableBuilder.HasCheckConstraint("ck_entries_amount_positive", "amount > 0"));

        builder.HasKey(entry => entry.Id);

        builder.Property(entry => entry.Id)
            .HasColumnName("id");

        builder.Property(entry => entry.TransactionId)
            .HasColumnName("transaction_id");

        builder.Property(entry => entry.AccountId)
            .HasColumnName("account_id");

        builder.Property(entry => entry.Direction)
            .HasColumnName("direction")
            .HasConversion(new EnumCodeConverter<EntryDirection>())
            .HasMaxLength(16)
            .IsRequired();

        builder.Property(entry => entry.Amount)
            .HasColumnName("amount")
            .HasPrecision(21, 2)
            .IsRequired();

        builder.Property(entry => entry.Currency)
            .HasColumnName("currency")
            .HasMaxLength(3)
            .IsRequired();

        builder.Property(entry => entry.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.HasIndex(entry => entry.TransactionId, "ix_entries_transaction_id");

        builder.HasIndex(
                entry => new { entry.AccountId, entry.CreatedAt },
                "ix_entries_account_id_created_at")
            .IsDescending(false, true);

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(entry => entry.AccountId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
