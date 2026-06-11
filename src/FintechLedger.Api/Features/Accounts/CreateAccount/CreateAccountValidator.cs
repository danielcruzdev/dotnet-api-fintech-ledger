using FluentValidation;

namespace FintechLedger.Api.Features.Accounts.CreateAccount;

public sealed class CreateAccountValidator : AbstractValidator<CreateAccountCommand>
{
    public CreateAccountValidator()
    {
        RuleFor(command => command.Name)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(command => command.Type)
            .IsInEnum();

        RuleFor(command => command.Currency)
            .NotEmpty()
            .Length(3)
            .Matches("^[A-Z]{3}$")
            .WithMessage("Currency must be a three-character uppercase ISO 4217 code.");

        RuleFor(command => command.ExternalId)
            .MaximumLength(256)
            .When(command => command.ExternalId is not null);
    }
}
