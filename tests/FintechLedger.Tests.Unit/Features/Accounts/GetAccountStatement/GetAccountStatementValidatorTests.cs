using FintechLedger.Api.Common.Pagination;
using FintechLedger.Api.Features.Accounts.GetAccountStatement;
using FluentAssertions;
using FluentValidation.Results;

namespace FintechLedger.Tests.Unit.Features.Accounts.GetAccountStatement;

public sealed class GetAccountStatementValidatorTests
{
    private readonly GetAccountStatementValidator _validator = new();

    [Fact]
    public async Task Validate_WhenQueryIsValid_ReturnsNoErrors()
    {
        GetAccountStatementQuery query = new(
            Guid.NewGuid(),
            DateTime.UtcNow.AddDays(-1),
            DateTime.UtcNow,
            new PagedRequest(1, 50));

        ValidationResult result = await _validator.ValidateAsync(query);

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(0, 50)]
    [InlineData(1, 0)]
    [InlineData(1, 201)]
    public async Task Validate_WhenPaginationIsInvalid_ReturnsPaginationError(
        int page,
        int pageSize)
    {
        GetAccountStatementQuery query = new(
            Guid.NewGuid(),
            null,
            null,
            new PagedRequest(page, pageSize));

        ValidationResult result = await _validator.ValidateAsync(query);

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task Validate_WhenEndDateIsBeforeStartDate_ReturnsDateError()
    {
        GetAccountStatementQuery query = new(
            Guid.NewGuid(),
            DateTime.UtcNow,
            DateTime.UtcNow.AddDays(-1),
            new PagedRequest());

        ValidationResult result = await _validator.ValidateAsync(query);

        result.Errors.Should().Contain(error => error.PropertyName == nameof(query.EndDate));
    }
}
