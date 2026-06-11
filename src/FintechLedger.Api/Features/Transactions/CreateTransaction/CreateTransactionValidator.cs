using System.Numerics;
using FintechLedger.Domain.Enums;
using FluentValidation;

namespace FintechLedger.Api.Features.Transactions.CreateTransaction;

public sealed class CreateTransactionValidator : AbstractValidator<CreateTransactionCommand>
{
    public CreateTransactionValidator()
    {
        RuleFor(command => command.IdempotencyKey)
            .NotEmpty()
            .MaximumLength(256);

        RuleFor(command => command.Type)
            .IsInEnum();

        RuleFor(command => command.Entries)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .Must(entries => entries.Count >= 2)
            .WithMessage("At least two entries are required.");

        RuleForEach(command => command.Entries)
            .SetValidator(new CreateTransactionEntryValidator())
            .When(command => command.Entries is not null);

        RuleFor(command => command.Entries)
            .Must(HaveConsistentCurrencies)
            .WithMessage("All entries must use the same currency.")
            .When(command => command.Entries is not null);

        RuleFor(command => command.Entries)
            .Must(BeBalanced)
            .WithMessage("The sum of debits must equal the sum of credits.")
            .When(command => command.Entries is not null);
    }

    private static bool HaveConsistentCurrencies(
        IReadOnlyList<CreateTransactionEntryCommand> entries) =>
        entries.Count == 0
        || entries.Select(entry => entry.Currency).Distinct(StringComparer.Ordinal).Count() == 1;

    private static bool BeBalanced(IReadOnlyList<CreateTransactionEntryCommand> entries)
    {
        BigInteger debits = entries
            .Where(entry => entry.Direction == EntryDirection.Debit)
            .Aggregate(BigInteger.Zero, (total, entry) => total + entry.Amount);
        BigInteger credits = entries
            .Where(entry => entry.Direction == EntryDirection.Credit)
            .Aggregate(BigInteger.Zero, (total, entry) => total + entry.Amount);

        return debits == credits;
    }

    private sealed class CreateTransactionEntryValidator
        : AbstractValidator<CreateTransactionEntryCommand>
    {
        public CreateTransactionEntryValidator()
        {
            RuleFor(entry => entry.AccountId)
                .NotEmpty();

            RuleFor(entry => entry.Direction)
                .IsInEnum();

            RuleFor(entry => entry.Amount)
                .GreaterThan(0);

            RuleFor(entry => entry.Currency)
                .NotEmpty()
                .Length(3)
                .Matches("^[A-Z]{3}$")
                .WithMessage("Currency must be a three-character uppercase ISO 4217 code.");
        }
    }
}
