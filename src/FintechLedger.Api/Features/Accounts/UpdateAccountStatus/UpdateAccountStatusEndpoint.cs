using Carter;
using ErrorOr;
using FintechLedger.Api.Common.Extensions;
using FintechLedger.Domain.Enums;
using MediatR;

namespace FintechLedger.Api.Features.Accounts.UpdateAccountStatus;

public sealed class UpdateAccountStatusEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPatch(
            "/api/v1/accounts/{id}/status",
            async (
                string id,
                UpdateAccountStatusRequest request,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                List<Error> errors = [];

                Guid accountId = ParseAccountId(id, errors);
                AccountStatus newStatus = ParseStatus(request.Status, errors);

                if (errors.Count > 0)
                {
                    ErrorOr<UpdateAccountStatusResponse> validationErrors =
                        ErrorOrFactory.From<UpdateAccountStatusResponse>(errors);

                    return validationErrors.ToApiResult();
                }

                ErrorOr<UpdateAccountStatusResponse> result = await sender.Send(
                    new UpdateAccountStatusCommand(accountId, newStatus),
                    cancellationToken);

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

    private static AccountStatus ParseStatus(string? value, List<Error> errors)
    {
        bool isNamedValue = value is not null
            && Enum.GetNames<AccountStatus>()
                .Any(name => string.Equals(name, value, StringComparison.OrdinalIgnoreCase));

        if (isNamedValue
            && Enum.TryParse(value, ignoreCase: true, out AccountStatus parsed))
        {
            return parsed;
        }

        string allowedValues = string.Join(
            ", ",
            Enum.GetNames<AccountStatus>().Select(name => name.ToUpperInvariant()));

        errors.Add(Error.Validation(
            nameof(UpdateAccountStatusRequest.Status),
            $"Status must be one of: {allowedValues}."));

        return default;
    }
}

public sealed record UpdateAccountStatusRequest(string? Status);
