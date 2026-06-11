using System.Text.Json.Serialization;

namespace FintechLedger.Domain.Enums;

[JsonConverter(typeof(JsonStringEnumConverter<TransactionType>))]
public enum TransactionType
{
    [JsonStringEnumMemberName("PIX_IN")]
    PixIn,

    [JsonStringEnumMemberName("PIX_OUT")]
    PixOut,

    [JsonStringEnumMemberName("TED_IN")]
    TedIn,

    [JsonStringEnumMemberName("TED_OUT")]
    TedOut,

    [JsonStringEnumMemberName("BILL_PAYMENT")]
    BillPayment,

    [JsonStringEnumMemberName("DEPOSIT")]
    Deposit,

    [JsonStringEnumMemberName("WITHDRAWAL")]
    Withdrawal,

    [JsonStringEnumMemberName("P2P_TRANSFER")]
    P2PTransfer,

    [JsonStringEnumMemberName("FEE")]
    Fee,

    [JsonStringEnumMemberName("REFUND")]
    Refund,

    [JsonStringEnumMemberName("CHARGEBACK")]
    Chargeback,

    [JsonStringEnumMemberName("INVEST_BUY")]
    InvestBuy,

    [JsonStringEnumMemberName("INVEST_REDEEM")]
    InvestRedeem,

    [JsonStringEnumMemberName("SALARY_DEPOSIT")]
    SalaryDeposit,

    [JsonStringEnumMemberName("MOBILE_RECHARGE")]
    MobileRecharge,

    [JsonStringEnumMemberName("CARD_PURCHASE")]
    CardPurchase,

    [JsonStringEnumMemberName("INTEREST")]
    Interest,

    [JsonStringEnumMemberName("ADJUSTMENT")]
    Adjustment
}
