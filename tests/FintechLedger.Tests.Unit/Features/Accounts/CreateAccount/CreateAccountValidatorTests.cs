using FintechLedger.Api.Features.Accounts.CreateAccount;
using FintechLedger.Domain.Enums;
using FluentAssertions;
using FluentValidation.Results;

namespace FintechLedger.Tests.Unit.Features.Accounts.CreateAccount;

public sealed class CreateAccountValidatorTests
{
    private readonly CreateAccountValidator _validator = new();

    [Fact]
    public async Task Validate_WhenCommandIsValid_ReturnsNoErrors()
    {
        CreateAccountCommand command = new(
            "Customer Wallet",
            AccountType.Liability,
            "BRL",
            ExternalId: "customer:123");

        ValidationResult result = await _validator.ValidateAsync(command);

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task Validate_WhenNameIsEmpty_ReturnsNameError()
    {
        CreateAccountCommand command = new(string.Empty, AccountType.Asset, "BRL");

        ValidationResult result = await _validator.ValidateAsync(command);

        result.Errors.Should().Contain(error => error.PropertyName == nameof(command.Name));
    }

    [Fact]
    public async Task Validate_WhenNameExceedsMaximumLength_ReturnsNameError()
    {
        CreateAccountCommand command = new(new string('A', 201), AccountType.Asset, "BRL");

        ValidationResult result = await _validator.ValidateAsync(command);

        result.Errors.Should().Contain(error => error.PropertyName == nameof(command.Name));
    }

    [Fact]
    public async Task Validate_WhenTypeIsInvalid_ReturnsTypeError()
    {
        CreateAccountCommand command = new("Invalid Type", (AccountType)999, "BRL");

        ValidationResult result = await _validator.ValidateAsync(command);

        result.Errors.Should().Contain(error => error.PropertyName == nameof(command.Type));
    }

    [Theory]
    [InlineData("")]
    [InlineData("BR")]
    [InlineData("BRLL")]
    [InlineData("brl")]
    [InlineData("B1L")]
    public async Task Validate_WhenCurrencyIsInvalid_ReturnsCurrencyError(string currency)
    {
        CreateAccountCommand command = new("Invalid Currency", AccountType.Asset, currency);

        ValidationResult result = await _validator.ValidateAsync(command);

        result.Errors.Should().Contain(error => error.PropertyName == nameof(command.Currency));
    }

    [Fact]
    public async Task Validate_WhenExternalIdExceedsMaximumLength_ReturnsExternalIdError()
    {
        CreateAccountCommand command = new(
            "Customer Wallet",
            AccountType.Asset,
            "BRL",
            ExternalId: new string('A', 257));

        ValidationResult result = await _validator.ValidateAsync(command);

        result.Errors.Should().Contain(error => error.PropertyName == nameof(command.ExternalId));
    }
}
