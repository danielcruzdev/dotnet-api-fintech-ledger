using FintechLedger.Domain.Enums;

namespace FintechLedger.Domain.Entities;

public sealed class Transaction
{
    public Guid Id { get; set; }

    public string IdempotencyKey { get; set; } = string.Empty;

    public TransactionType Type { get; set; }

    public string? Description { get; set; }

    public TransactionStatus Status { get; set; }

    public Dictionary<string, object>? Metadata { get; set; }

    public IReadOnlyList<Entry> Entries { get; set; } = new List<Entry>();

    public DateTime CreatedAt { get; set; }

    public DateTime? CommittedAt { get; set; }

    public DateTime? VoidedAt { get; set; }
}
