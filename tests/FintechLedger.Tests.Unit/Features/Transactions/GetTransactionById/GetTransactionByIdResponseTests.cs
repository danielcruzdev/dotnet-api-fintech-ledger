using FintechLedger.Api.Features.Transactions.GetTransactionById;
using FintechLedger.Domain.Entities;
using FintechLedger.Domain.Enums;
using FluentAssertions;
using LedgerTransaction = FintechLedger.Domain.Entities.Transaction;

namespace FintechLedger.Tests.Unit.Features.Transactions.GetTransactionById;

public sealed class GetTransactionByIdResponseTests
{
    [Fact]
    public void FromTransaction_MapsAllFieldsAndOrdersEntries()
    {
        DateTime createdAt = DateTime.UtcNow;
        Guid transactionId = Guid.NewGuid();
        LedgerTransaction transaction = new()
        {
            Id = transactionId,
            IdempotencyKey = "get-transaction-test",
            Type = TransactionType.PixIn,
            Description = "Test transaction",
            Status = TransactionStatus.Committed,
            Metadata = new Dictionary<string, object>
            {
                ["source"] = "unit-test"
            },
            CreatedAt = createdAt,
            CommittedAt = createdAt,
            Entries =
            [
                CreateEntry(transactionId, createdAt.AddSeconds(1)),
                CreateEntry(transactionId, createdAt)
            ]
        };

        GetTransactionByIdResponse response =
            GetTransactionByIdResponse.FromTransaction(transaction);

        response.Id.Should().Be(transaction.Id);
        response.IdempotencyKey.Should().Be(transaction.IdempotencyKey);
        response.Type.Should().Be(transaction.Type);
        response.Description.Should().Be(transaction.Description);
        response.Status.Should().Be(transaction.Status);
        response.Metadata.Should().BeSameAs(transaction.Metadata);
        response.Entries.Select(entry => entry.CreatedAt).Should().BeInAscendingOrder();
        response.Entries.Should().OnlyContain(entry =>
            entry.TransactionId == transaction.Id
            && entry.Amount == 1000
            && entry.Currency == "BRL");
        response.CreatedAt.Should().Be(transaction.CreatedAt);
        response.CommittedAt.Should().Be(transaction.CommittedAt);
        response.VoidedAt.Should().BeNull();

        static Entry CreateEntry(Guid transactionId, DateTime entryCreatedAt) =>
            new()
            {
                Id = Guid.NewGuid(),
                TransactionId = transactionId,
                AccountId = Guid.NewGuid(),
                Direction = EntryDirection.Debit,
                Amount = 1000,
                Currency = "BRL",
                CreatedAt = entryCreatedAt
            };
    }
}
