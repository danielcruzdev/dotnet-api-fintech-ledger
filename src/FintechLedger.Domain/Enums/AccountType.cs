using System.Text.Json.Serialization;

namespace FintechLedger.Domain.Enums;

[JsonConverter(typeof(JsonStringEnumConverter<AccountType>))]
public enum AccountType
{
    [JsonStringEnumMemberName("ASSET")]
    Asset,

    [JsonStringEnumMemberName("LIABILITY")]
    Liability,

    [JsonStringEnumMemberName("REVENUE")]
    Revenue,

    [JsonStringEnumMemberName("EXPENSE")]
    Expense,

    [JsonStringEnumMemberName("EQUITY")]
    Equity
}
