using FluentValidation;

namespace FintechLedger.Api.Features.Transactions.VoidTransaction;

public sealed class VoidTransactionValidator : AbstractValidator<VoidTransactionCommand>
{
    public VoidTransactionValidator()
    {
        RuleFor(command => command.TransactionId)
            .NotEmpty();
    }
}
