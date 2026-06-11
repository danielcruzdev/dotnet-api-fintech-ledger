using ErrorOr;
using FintechLedger.Domain.Enums;
using MediatR;

namespace FintechLedger.Api.Features.Accounts.CreateAccount;

public sealed record CreateAccountCommand(
    string Name,
    AccountType Type,
    string Currency,
    Dictionary<string, object>? Metadata = null,
    string? ExternalId = null)
    : IRequest<ErrorOr<CreateAccountResponse>>;
