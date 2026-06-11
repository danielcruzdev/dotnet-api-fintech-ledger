using System.Text.Json.Serialization;

namespace FintechLedger.Domain.Enums;

[JsonConverter(typeof(JsonStringEnumConverter<AccountStatus>))]
public enum AccountStatus
{
    [JsonStringEnumMemberName("ACTIVE")]
    Active,

    [JsonStringEnumMemberName("FROZEN")]
    Frozen,

    [JsonStringEnumMemberName("CLOSED")]
    Closed
}
