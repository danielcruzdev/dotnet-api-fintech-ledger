using FintechLedger.Api.Common.Pagination;
using FintechLedger.Api.Features.Accounts.ListAccounts;
using FluentAssertions;
using FluentValidation.Results;

namespace FintechLedger.Tests.Unit.Features.Accounts.ListAccounts;

public sealed class ListAccountsValidatorTests
{
    private readonly ListAccountsValidator _validator = new();

    [Fact]
    public async Task Validate_WhenQueryIsValid_ReturnsNoErrors()
    {
        ListAccountsQuery query = new(null, null, "BRL", new PagedRequest());

        ValidationResult result = await _validator.ValidateAsync(query);

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task Validate_WhenPaginationIsInvalid_ReturnsPaginationError(
        int page,
        int pageSize)
    {
        ListAccountsQuery query = new(null, null, null, new PagedRequest(page, pageSize));

        ValidationResult result = await _validator.ValidateAsync(query);

        result.IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData("BR")]
    [InlineData("brl")]
    [InlineData("B1L")]
    public async Task Validate_WhenCurrencyIsInvalid_ReturnsCurrencyError(string currency)
    {
        ListAccountsQuery query = new(null, null, currency, new PagedRequest());

        ValidationResult result = await _validator.ValidateAsync(query);

        result.Errors.Should().Contain(error => error.PropertyName == nameof(query.Currency));
    }
}
