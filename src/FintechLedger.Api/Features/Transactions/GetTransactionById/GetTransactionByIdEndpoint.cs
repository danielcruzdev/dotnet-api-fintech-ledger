using Carter;
using ErrorOr;
using FintechLedger.Api.Common.Extensions;
using MediatR;

namespace FintechLedger.Api.Features.Transactions.GetTransactionById;

public sealed class GetTransactionByIdEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "/api/v1/transactions/{id}",
            async (string id, ISender sender, CancellationToken cancellationToken) =>
            {
                if (!Guid.TryParse(id, out Guid transactionId))
                {
                    ErrorOr<GetTransactionByIdResponse> validationError =
                        Error.Validation(nameof(id), "Id must be a valid UUID.");

                    return validationError.ToApiResult();
                }

                ErrorOr<GetTransactionByIdResponse> result =
                    await sender.Send(
                        new GetTransactionByIdQuery(transactionId),
                        cancellationToken);

                return result.ToApiResult();
            });
    }
}
