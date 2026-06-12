using FintechLedger.Domain.Enums;

namespace FintechLedger.Domain.Entities;

public sealed class Entry
{
    public Guid Id { get; set; }

    public Guid TransactionId { get; set; }

    public Guid AccountId { get; set; }

    public EntryDirection Direction { get; set; }

    public decimal Amount { get; set; }

    public string Currency { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
