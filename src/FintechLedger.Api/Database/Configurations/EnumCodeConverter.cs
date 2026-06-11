using System.Reflection;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace FintechLedger.Api.Database.Configurations;

internal sealed class EnumCodeConverter<TEnum>()
    : ValueConverter<TEnum, string>(
        value => EnumCode<TEnum>.ToCode(value),
        value => EnumCode<TEnum>.FromCode(value))
    where TEnum : struct, Enum;

internal static class EnumCode<TEnum>
    where TEnum : struct, Enum
{
    private static readonly IReadOnlyDictionary<TEnum, string> CodesByValue = Enum
        .GetValues<TEnum>()
        .ToDictionary(value => value, GetCode);

    private static readonly IReadOnlyDictionary<string, TEnum> ValuesByCode = CodesByValue
        .ToDictionary(pair => pair.Value, pair => pair.Key, StringComparer.Ordinal);

    public static string ToCode(TEnum value) => CodesByValue[value];

    public static TEnum FromCode(string code) => ValuesByCode[code];

    private static string GetCode(TEnum value)
    {
        MemberInfo member = typeof(TEnum).GetMember(value.ToString()).Single();

        return member.GetCustomAttribute<JsonStringEnumMemberNameAttribute>()?.Name
            ?? value.ToString();
    }
}
