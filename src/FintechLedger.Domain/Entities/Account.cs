using FintechLedger.Domain.Enums;

namespace FintechLedger.Domain.Entities;

public sealed class Account
{
    public Guid Id { get; set; }

    public string? ExternalId { get; set; }

    public string Name { get; set; } = string.Empty;

    public AccountType Type { get; set; }

    public string Currency { get; set; } = string.Empty;

    public AccountStatus Status { get; set; }

    public Dictionary<string, object>? Metadata { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
