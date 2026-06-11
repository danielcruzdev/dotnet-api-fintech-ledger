using FluentValidation;

namespace FintechLedger.Api.Features.Accounts.UpdateAccountStatus;

public sealed class UpdateAccountStatusValidator : AbstractValidator<UpdateAccountStatusCommand>
{
    public UpdateAccountStatusValidator()
    {
        RuleFor(command => command.AccountId)
            .NotEmpty();

        RuleFor(command => command.NewStatus)
            .IsInEnum();
    }
}
