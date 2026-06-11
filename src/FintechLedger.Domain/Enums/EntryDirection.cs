using System.Text.Json.Serialization;

namespace FintechLedger.Domain.Enums;

[JsonConverter(typeof(JsonStringEnumConverter<EntryDirection>))]
public enum EntryDirection
{
    [JsonStringEnumMemberName("DEBIT")]
    Debit,

    [JsonStringEnumMemberName("CREDIT")]
    Credit
}
