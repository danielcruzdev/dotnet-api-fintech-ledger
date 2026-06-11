using Carter;
using ErrorOr;
using FintechLedger.Api.Common.Extensions;
using MediatR;

namespace FintechLedger.Api.Features.Accounts.GetAccountById;

public sealed class GetAccountByIdEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "/api/v1/accounts/{id}",
            async (string id, ISender sender, CancellationToken cancellationToken) =>
            {
                if (!Guid.TryParse(id, out Guid accountId))
                {
                    ErrorOr<GetAccountByIdResponse> validationError =
                        Error.Validation(nameof(id), "Id must be a valid UUID.");

                    return validationError.ToApiResult();
                }

                ErrorOr<GetAccountByIdResponse> result =
                    await sender.Send(new GetAccountByIdQuery(accountId), cancellationToken);

                return result.ToApiResult();
            });
    }
}
