using Carter;
using ErrorOr;
using FintechLedger.Api.Common.Extensions;
using MediatR;

namespace FintechLedger.Api.Features.Accounts.CreateAccount;

public sealed class CreateAccountEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost(
            "/api/v1/accounts",
            async (
                CreateAccountCommand command,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                ErrorOr<CreateAccountResponse> result =
                    await sender.Send(command, cancellationToken);

                return result.IsError
                    ? result.ToApiResult()
                    : result.ToCreatedResult($"/api/v1/accounts/{result.Value.Id}");
            });
    }
}
