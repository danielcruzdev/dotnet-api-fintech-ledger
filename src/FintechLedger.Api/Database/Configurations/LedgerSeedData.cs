namespace FintechLedger.Api.Database.Configurations;

internal static class LedgerSeedData
{
    public static readonly Guid SettlementBankAccountId =
        Guid.Parse("01945f5d-ec00-7000-8000-000000000001");

    public static readonly Guid FeesRevenueAccountId =
        Guid.Parse("01945f5d-ec00-7000-8000-000000000002");

    public static readonly Guid RefundsExpenseAccountId =
        Guid.Parse("01945f5d-ec00-7000-8000-000000000003");

    public static readonly DateTime CreatedAt =
        new(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
}
