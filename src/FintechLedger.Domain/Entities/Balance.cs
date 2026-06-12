namespace FintechLedger.Domain.Entities;

public sealed class Balance
{
    public Guid AccountId { get; set; }

    public string Currency { get; set; } = string.Empty;

    public decimal Available { get; set; }

    public decimal OnHold { get; set; }

    public decimal TotalDebits { get; set; }

    public decimal TotalCredits { get; set; }

    public long Version { get; set; }

    public DateTime UpdatedAt { get; set; }
}
