using Carter;
using ErrorOr;
using FintechLedger.Api.Common.Extensions;
using MediatR;

namespace FintechLedger.Api.Features.Transactions.VoidTransaction;

public sealed class VoidTransactionEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost(
            "/api/v1/transactions/{id}/void",
            async (string id, ISender sender, CancellationToken cancellationToken) =>
            {
                if (!Guid.TryParse(id, out Guid transactionId))
                {
                    ErrorOr<VoidTransactionResponse> validationError =
                        Error.Validation(nameof(id), "Id must be a valid UUID.");

                    return validationError.ToApiResult();
                }

                ErrorOr<VoidTransactionResponse> result = await sender.Send(
                    new VoidTransactionCommand(transactionId),
                    cancellationToken);

                return result.IsError
                    ? result.ToApiResult()
                    : Results.Created(
                        $"/api/v1/transactions/{result.Value.Id}",
                        result.Value);
            });
    }
}
