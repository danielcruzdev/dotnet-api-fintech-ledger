using FintechLedger.Api.Common.Pagination;
using FintechLedger.Api.Features.Transactions.ListTransactions;
using FluentAssertions;
using FluentValidation.Results;

namespace FintechLedger.Tests.Unit.Features.Transactions.ListTransactions;

public sealed class ListTransactionsValidatorTests
{
    private readonly ListTransactionsValidator _validator = new();

    [Fact]
    public async Task Validate_WhenQueryIsValid_ReturnsNoErrors()
    {
        DateTime timestamp = DateTime.UtcNow;
        ListTransactionsQuery query = new(
            null,
            null,
            null,
            timestamp.AddDays(-1),
            timestamp,
            new PagedRequest());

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
        ListTransactionsQuery query = new(
            null,
            null,
            null,
            null,
            null,
            new PagedRequest(page, pageSize));

        ValidationResult result = await _validator.ValidateAsync(query);

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task Validate_WhenEndDateIsBeforeStartDate_ReturnsEndDateError()
    {
        DateTime timestamp = DateTime.UtcNow;
        ListTransactionsQuery query = new(
            null,
            null,
            null,
            timestamp,
            timestamp.AddSeconds(-1),
            new PagedRequest());

        ValidationResult result = await _validator.ValidateAsync(query);

        result.Errors.Should().Contain(error => error.PropertyName == nameof(query.EndDate));
    }
}
