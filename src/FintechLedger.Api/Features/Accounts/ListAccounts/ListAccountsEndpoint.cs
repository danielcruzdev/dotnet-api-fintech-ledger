using Carter;
using ErrorOr;
using FintechLedger.Api.Common.Extensions;
using FintechLedger.Api.Common.Pagination;
using FintechLedger.Domain.Enums;
using MediatR;

namespace FintechLedger.Api.Features.Accounts.ListAccounts;

public sealed class ListAccountsEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "/api/v1/accounts",
            async (
                [AsParameters] ListAccountsRequest request,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                List<Error> errors = [];

                AccountType? type =
                    ParseEnum<AccountType>(request.Type, nameof(request.Type), errors);
                AccountStatus? status =
                    ParseEnum<AccountStatus>(request.Status, nameof(request.Status), errors);
                int page = ParseInteger(request.Page, nameof(request.Page), defaultValue: 1, errors);
                int pageSize = ParseInteger(
                    request.PageSize,
                    nameof(request.PageSize),
                    defaultValue: 20,
                    errors);

                if (errors.Count > 0)
                {
                    ErrorOr<PagedResponse<ListAccountsResponse>> validationErrors =
                        ErrorOrFactory.From<PagedResponse<ListAccountsResponse>>(errors);

                    return validationErrors.ToApiResult();
                }

                ListAccountsQuery query = new(
                    type,
                    status,
                    request.Currency,
                    new PagedRequest(page, pageSize));

                ErrorOr<PagedResponse<ListAccountsResponse>> result =
                    await sender.Send(query, cancellationToken);

                return result.ToApiResult();
            });
    }

    private static TEnum? ParseEnum<TEnum>(
        string? value,
        string propertyName,
        List<Error> errors)
        where TEnum : struct, Enum
    {
        if (value is null)
        {
            return null;
        }

        bool isNamedValue = Enum.GetNames<TEnum>()
            .Any(name => string.Equals(name, value, StringComparison.OrdinalIgnoreCase));

        if (isNamedValue && Enum.TryParse(value, ignoreCase: true, out TEnum parsed))
        {
            return parsed;
        }

        string allowedValues = string.Join(
            ", ",
            Enum.GetNames<TEnum>().Select(name => name.ToUpperInvariant()));

        errors.Add(Error.Validation(
            propertyName,
            $"{propertyName} must be one of: {allowedValues}."));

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

public sealed record ListAccountsRequest
{
    public string? Type { get; init; }

    public string? Status { get; init; }

    public string? Currency { get; init; }

    public string? Page { get; init; }

    public string? PageSize { get; init; }
}
