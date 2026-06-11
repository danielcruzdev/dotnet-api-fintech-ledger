using Carter;
using ErrorOr;
using FintechLedger.Api.Common.Extensions;
using MediatR;

namespace FintechLedger.Api.Features.Accounts.GetAccountBalance;

public sealed class GetAccountBalanceEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "/api/v1/accounts/{id}/balance",
            async (string id, ISender sender, CancellationToken cancellationToken) =>
            {
                if (!Guid.TryParse(id, out Guid accountId))
                {
                    ErrorOr<GetAccountBalanceResponse> validationError =
                        Error.Validation(nameof(id), "Id must be a valid UUID.");

                    return validationError.ToApiResult();
                }

                ErrorOr<GetAccountBalanceResponse> result =
                    await sender.Send(
                        new GetAccountBalanceQuery(accountId),
                        cancellationToken);

                return result.ToApiResult();
            });
    }
}
