using FintechLedger.Domain.Entities;
using FintechLedger.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FintechLedger.Api.Database.Configurations;

public sealed class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.ToTable("transactions");

        builder.HasKey(transaction => transaction.Id);

        builder.Property(transaction => transaction.Id)
            .HasColumnName("id");

        builder.Property(transaction => transaction.IdempotencyKey)
            .HasColumnName("idempotency_key")
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(transaction => transaction.Type)
            .HasColumnName("type")
            .HasConversion(new EnumCodeConverter<TransactionType>())
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(transaction => transaction.Description)
            .HasColumnName("description")
            .HasColumnType("text");

        builder.Property(transaction => transaction.Status)
            .HasColumnName("status")
            .HasConversion(new EnumCodeConverter<TransactionStatus>())
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(transaction => transaction.Metadata)
            .HasColumnName("metadata")
            .HasColumnType("jsonb");

        builder.Property(transaction => transaction.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.Property(transaction => transaction.CommittedAt)
            .HasColumnName("committed_at")
            .HasColumnType("timestamptz");

        builder.Property(transaction => transaction.VoidedAt)
            .HasColumnName("voided_at")
            .HasColumnType("timestamptz");

        builder.HasIndex(transaction => transaction.IdempotencyKey, "ix_transactions_idempotency_key")
            .IsUnique();

        builder.HasIndex(
            transaction => new { transaction.Type, transaction.Status },
            "ix_transactions_type_status");

        builder.HasIndex(transaction => transaction.CreatedAt, "ix_transactions_created_at")
            .IsDescending();

        builder.HasMany(transaction => transaction.Entries)
            .WithOne()
            .HasForeignKey(entry => entry.TransactionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
