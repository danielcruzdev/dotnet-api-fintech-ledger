using System.Reflection;
using System.Text.Json.Serialization;
using Carter;
using ErrorOr;
using FintechLedger.Api.Common.Extensions;
using FintechLedger.Domain.Enums;
using MediatR;

namespace FintechLedger.Api.Features.Transactions.CreateTransaction;

public sealed class CreateTransactionEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost(
            "/api/v1/transactions",
            async (
                CreateTransactionRequest request,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                List<Error> errors = [];
                TransactionType type =
                    ParseEnumCode<TransactionType>(request.Type, nameof(request.Type), errors);
                CreateTransactionEntryCommand[] entries = (request.Entries ?? [])
                    .Select((entry, index) => new CreateTransactionEntryCommand(
                        entry.AccountId,
                        ParseEnumCode<EntryDirection>(
                            entry.Direction,
                            $"{nameof(request.Entries)}[{index}].{nameof(entry.Direction)}",
                            errors),
                        entry.Amount,
                        entry.Currency ?? string.Empty))
                    .ToArray();

                if (errors.Count > 0)
                {
                    ErrorOr<CreateTransactionResponse> validationErrors =
                        ErrorOrFactory.From<CreateTransactionResponse>(errors);

                    return validationErrors.ToApiResult();
                }

                CreateTransactionCommand command = new(
                    request.IdempotencyKey ?? string.Empty,
                    type,
                    request.Description,
                    request.Metadata,
                    entries);

                ErrorOr<CreateTransactionResponse> result =
                    await sender.Send(command, cancellationToken);

                if (result.IsError)
                {
                    return result.ToApiResult();
                }

                return result.Value.IsIdempotent
                    ? Results.Ok(result.Value)
                    : Results.Created($"/api/v1/transactions/{result.Value.Id}", result.Value);
            });
    }

    private static TEnum ParseEnumCode<TEnum>(
        string? value,
        string propertyName,
        List<Error> errors)
        where TEnum : struct, Enum
    {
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

        return default;
    }
}

public sealed record CreateTransactionRequest(
    string? IdempotencyKey,
    string? Type,
    string? Description,
    Dictionary<string, object>? Metadata,
    IReadOnlyList<CreateTransactionEntryRequest>? Entries);

public sealed record CreateTransactionEntryRequest(
    Guid AccountId,
    string? Direction,
    decimal Amount,
    string? Currency);
