namespace FintechLedger.Domain.Entities;

public sealed class Balance
{
    public Guid AccountId { get; set; }

    public string Currency { get; set; } = string.Empty;

    public long Available { get; set; }

    public long OnHold { get; set; }

    public long TotalDebits { get; set; }

    public long TotalCredits { get; set; }

    public long Version { get; set; }

    public DateTime UpdatedAt { get; set; }
}
