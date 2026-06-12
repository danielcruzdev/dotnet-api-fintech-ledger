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
        decimal debits = entries
            .Where(entry => entry.Direction == EntryDirection.Debit)
            .Sum(entry => entry.Amount);
        decimal credits = entries
            .Where(entry => entry.Direction == EntryDirection.Credit)
            .Sum(entry => entry.Amount);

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
                .GreaterThan(0)
                .LessThanOrEqualTo(9_999_999_999_999_999_999.99m)
                .Must(HaveAtMostTwoDecimalPlaces)
                .WithMessage("Amount must have at most two decimal places.");

            RuleFor(entry => entry.Currency)
                .NotEmpty()
                .Length(3)
                .Matches("^[A-Z]{3}$")
                .WithMessage("Currency must be a three-character uppercase ISO 4217 code.");
        }

        private static bool HaveAtMostTwoDecimalPlaces(decimal amount)
        {
            int scale = (decimal.GetBits(amount)[3] >> 16) & 0xFF;

            return scale <= 2;
        }
    }
}
