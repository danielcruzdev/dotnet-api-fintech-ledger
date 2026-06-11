using System.Text.Json.Serialization;

namespace FintechLedger.Domain.Enums;

[JsonConverter(typeof(JsonStringEnumConverter<TransactionStatus>))]
public enum TransactionStatus
{
    [JsonStringEnumMemberName("COMMITTED")]
    Committed,

    [JsonStringEnumMemberName("VOIDED")]
    Voided
}
