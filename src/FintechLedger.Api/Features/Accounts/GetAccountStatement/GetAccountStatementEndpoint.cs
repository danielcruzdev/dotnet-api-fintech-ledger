using System.Globalization;
using Carter;
using ErrorOr;
using FintechLedger.Api.Common.Extensions;
using FintechLedger.Api.Common.Pagination;
using MediatR;

namespace FintechLedger.Api.Features.Accounts.GetAccountStatement;

public sealed class GetAccountStatementEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "/api/v1/accounts/{id}/statement",
            async (
                string id,
                [AsParameters] GetAccountStatementRequest request,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                List<Error> errors = [];

                Guid accountId = ParseAccountId(id, errors);
                DateTime? startDate =
                    ParseDate(request.StartDate, nameof(request.StartDate), errors);
                DateTime? endDate =
                    ParseDate(request.EndDate, nameof(request.EndDate), errors);
                int page = ParseInteger(request.Page, nameof(request.Page), defaultValue: 1, errors);
                int pageSize = ParseInteger(
                    request.PageSize,
                    nameof(request.PageSize),
                    defaultValue: 50,
                    errors);

                if (errors.Count > 0)
                {
                    ErrorOr<PagedResponse<GetAccountStatementResponse>> validationErrors =
                        ErrorOrFactory.From<PagedResponse<GetAccountStatementResponse>>(errors);

                    return validationErrors.ToApiResult();
                }

                GetAccountStatementQuery query = new(
                    accountId,
                    startDate,
                    endDate,
                    new PagedRequest(page, pageSize));

                ErrorOr<PagedResponse<GetAccountStatementResponse>> result =
                    await sender.Send(query, cancellationToken);

                return result.ToApiResult();
            });
    }

    private static Guid ParseAccountId(string value, List<Error> errors)
    {
        if (Guid.TryParse(value, out Guid accountId))
        {
            return accountId;
        }

        errors.Add(Error.Validation("id", "Id must be a valid UUID."));

        return Guid.Empty;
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

public sealed record GetAccountStatementRequest
{
    public string? StartDate { get; init; }

    public string? EndDate { get; init; }

    public string? Page { get; init; }

    public string? PageSize { get; init; }
}
