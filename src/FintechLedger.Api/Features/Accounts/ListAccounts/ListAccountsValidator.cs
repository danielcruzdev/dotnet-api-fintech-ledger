using FluentValidation;

namespace FintechLedger.Api.Features.Accounts.ListAccounts;

public sealed class ListAccountsValidator : AbstractValidator<ListAccountsQuery>
{
    public ListAccountsValidator()
    {
        RuleFor(query => query.Pagination.Page)
            .GreaterThanOrEqualTo(1);

        RuleFor(query => query.Pagination.PageSize)
            .InclusiveBetween(1, 100);

        RuleFor(query => query.Currency)
            .Length(3)
            .Matches("^[A-Z]{3}$")
            .WithMessage("Currency must be a three-character uppercase ISO 4217 code.")
            .When(query => query.Currency is not null);
    }
}
