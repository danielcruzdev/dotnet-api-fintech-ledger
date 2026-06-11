using FintechLedger.Api.Features.Transactions.VoidTransaction;
using FluentAssertions;
using FluentValidation.Results;

namespace FintechLedger.Tests.Unit.Features.Transactions.VoidTransaction;

public sealed class VoidTransactionValidatorTests
{
    private readonly VoidTransactionValidator _validator = new();

    [Fact]
    public async Task Validate_WhenTransactionIdIsValid_ReturnsNoErrors()
    {
        VoidTransactionCommand command = new(Guid.NewGuid());

        ValidationResult result = await _validator.ValidateAsync(command);

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task Validate_WhenTransactionIdIsEmpty_ReturnsTransactionIdError()
    {
        VoidTransactionCommand command = new(Guid.Empty);

        ValidationResult result = await _validator.ValidateAsync(command);

        result.Errors.Should().Contain(error =>
            error.PropertyName == nameof(command.TransactionId));
    }
}
