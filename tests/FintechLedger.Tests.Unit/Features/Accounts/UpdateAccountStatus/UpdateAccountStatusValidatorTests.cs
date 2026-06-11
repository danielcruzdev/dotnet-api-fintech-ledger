using FintechLedger.Api.Features.Accounts.UpdateAccountStatus;
using FintechLedger.Domain.Enums;
using FluentAssertions;
using FluentValidation.Results;

namespace FintechLedger.Tests.Unit.Features.Accounts.UpdateAccountStatus;

public sealed class UpdateAccountStatusValidatorTests
{
    private readonly UpdateAccountStatusValidator _validator = new();

    [Fact]
    public async Task Validate_WhenCommandIsValid_ReturnsNoErrors()
    {
        UpdateAccountStatusCommand command = new(Guid.NewGuid(), AccountStatus.Frozen);

        ValidationResult result = await _validator.ValidateAsync(command);

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task Validate_WhenAccountIdIsEmpty_ReturnsAccountIdError()
    {
        UpdateAccountStatusCommand command = new(Guid.Empty, AccountStatus.Frozen);

        ValidationResult result = await _validator.ValidateAsync(command);

        result.Errors.Should().Contain(error => error.PropertyName == nameof(command.AccountId));
    }

    [Fact]
    public async Task Validate_WhenStatusIsInvalid_ReturnsStatusError()
    {
        UpdateAccountStatusCommand command = new(Guid.NewGuid(), (AccountStatus)999);

        ValidationResult result = await _validator.ValidateAsync(command);

        result.Errors.Should().Contain(error => error.PropertyName == nameof(command.NewStatus));
    }
}
