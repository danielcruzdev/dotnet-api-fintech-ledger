using FluentValidation;

namespace FintechLedger.Api.Features.Accounts.GetAccountStatement;

public sealed class GetAccountStatementValidator : AbstractValidator<GetAccountStatementQuery>
{
    public GetAccountStatementValidator()
    {
        RuleFor(query => query.Pagination.Page)
            .GreaterThanOrEqualTo(1);

        RuleFor(query => query.Pagination.PageSize)
            .InclusiveBetween(1, 200);

        RuleFor(query => query.EndDate)
            .GreaterThanOrEqualTo(query => query.StartDate)
            .When(query => query.StartDate is not null && query.EndDate is not null)
            .WithMessage("EndDate must be greater than or equal to StartDate.");
    }
}
