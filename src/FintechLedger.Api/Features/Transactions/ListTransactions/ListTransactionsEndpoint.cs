using System.Globalization;
using System.Reflection;
using System.Text.Json.Serialization;
using Carter;
using ErrorOr;
using FintechLedger.Api.Common.Extensions;
using FintechLedger.Api.Common.Pagination;
using FintechLedger.Domain.Enums;
using MediatR;

namespace FintechLedger.Api.Features.Transactions.ListTransactions;

public sealed class ListTransactionsEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "/api/v1/transactions",
            async (
                [AsParameters] ListTransactionsRequest request,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                List<Error> errors = [];

                TransactionType? type =
                    ParseEnumCode<TransactionType>(request.Type, nameof(request.Type), errors);
                TransactionStatus? status =
                    ParseEnumCode<TransactionStatus>(request.Status, nameof(request.Status), errors);
                Guid? accountId =
                    ParseAccountId(request.AccountId, nameof(request.AccountId), errors);
                DateTime? startDate =
                    ParseDate(request.StartDate, nameof(request.StartDate), errors);
                DateTime? endDate =
                    ParseDate(request.EndDate, nameof(request.EndDate), errors);
                int page = ParseInteger(request.Page, nameof(request.Page), defaultValue: 1, errors);
                int pageSize = ParseInteger(
                    request.PageSize,
                    nameof(request.PageSize),
                    defaultValue: 20,
                    errors);

                if (errors.Count > 0)
                {
                    ErrorOr<PagedResponse<ListTransactionsResponse>> validationErrors =
                        ErrorOrFactory.From<PagedResponse<ListTransactionsResponse>>(errors);

                    return validationErrors.ToApiResult();
                }

                ListTransactionsQuery query = new(
                    type,
                    status,
                    accountId,
                    startDate,
                    endDate,
                    new PagedRequest(page, pageSize));

                ErrorOr<PagedResponse<ListTransactionsResponse>> result =
                    await sender.Send(query, cancellationToken);

                return result.ToApiResult();
            });
    }

    private static TEnum? ParseEnumCode<TEnum>(
        string? value,
        string propertyName,
        List<Error> errors)
        where TEnum : struct, Enum
    {
        if (value is null)
        {
            return null;
        }

        foreach (FieldInfo field in typeof(TEnum).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            string code = field.GetCustomAttribute<JsonStringEnumMemberNameAttribute>()?.Name
                ?? field.Name;

            if (string.Equals(code, value, StringComparison.OrdinalIgnoreCase))
            {
                return (TEnum)field.GetValue(null)!;
            }
        }

        string allowedValues = string.Join(
            ", ",
            typeof(TEnum)
                .GetFields(BindingFlags.Public | BindingFlags.Static)
                .Select(field =>
                    field.GetCustomAttribute<JsonStringEnumMemberNameAttribute>()?.Name
                    ?? field.Name.ToUpperInvariant()));

        errors.Add(Error.Validation(
            propertyName,
            $"{propertyName} must be one of: {allowedValues}."));

        return null;
    }

    private static Guid? ParseAccountId(
        string? value,
        string propertyName,
        List<Error> errors)
    {
        if (value is null)
        {
            return null;
        }

        if (Guid.TryParse(value, out Guid accountId))
        {
            return accountId;
        }

        errors.Add(Error.Validation(propertyName, $"{propertyName} must be a valid UUID."));

        return null;
    }

    private static DateTime? ParseDate(
        string? value,
        string propertyName,
        List<Error> errors)
    {
        if (value is null)
        {
            return null;
        }

        if (DateTimeOffset.TryParse(
            value,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out DateTimeOffset parsed))
        {
            return parsed.UtcDateTime;
        }

        errors.Add(Error.Validation(
            propertyName,
            $"{propertyName} must be a valid ISO 8601 date and time."));

        return null;
    }

    private static int ParseInteger(
        string? value,
        string propertyName,
        int defaultValue,
        List<Error> errors)
    {
        if (value is null)
        {
            return defaultValue;
        }

        if (int.TryParse(value, out int parsed))
        {
            return parsed;
        }

        errors.Add(Error.Validation(propertyName, $"{propertyName} must be a valid integer."));

        return defaultValue;
    }
}

public sealed record ListTransactionsRequest
{
    public string? Type { get; init; }

    public string? Status { get; init; }

    public string? AccountId { get; init; }

    public string? StartDate { get; init; }

    public string? EndDate { get; init; }

    public string? Page { get; init; }

    public string? PageSize { get; init; }
}
