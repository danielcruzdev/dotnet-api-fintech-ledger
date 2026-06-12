using FintechLedger.Api.Features.Transactions.CreateTransaction;
using FintechLedger.Domain.Enums;
using FluentAssertions;
using FluentValidation.Results;

namespace FintechLedger.Tests.Unit.Features.Transactions.CreateTransaction;

public sealed class CreateTransactionValidatorTests
{
    private readonly CreateTransactionValidator _validator = new();

    [Fact]
    public async Task Validate_WhenCommandIsBalanced_ReturnsNoErrors()
    {
        CreateTransactionCommand command = CreateCommand(
            new(Guid.NewGuid(), EntryDirection.Debit, 1000, "BRL"),
            new(Guid.NewGuid(), EntryDirection.Credit, 1000, "BRL"));

        ValidationResult result = await _validator.ValidateAsync(command);

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public async Task Validate_WhenIdempotencyKeyIsEmpty_ReturnsIdempotencyKeyError(
        string? idempotencyKey)
    {
        CreateTransactionCommand command = CreateCommand(
            new(Guid.NewGuid(), EntryDirection.Debit, 1000, "BRL"),
            new(Guid.NewGuid(), EntryDirection.Credit, 1000, "BRL")) with
        {
            IdempotencyKey = idempotencyKey!
        };

        ValidationResult result = await _validator.ValidateAsync(command);

        result.Errors.Should().Contain(error =>
            error.PropertyName == nameof(command.IdempotencyKey));
    }

    [Fact]
    public async Task Validate_WhenIdempotencyKeyExceedsMaximumLength_ReturnsIdempotencyKeyError()
    {
        CreateTransactionCommand command = CreateCommand(
            new(Guid.NewGuid(), EntryDirection.Debit, 1000, "BRL"),
            new(Guid.NewGuid(), EntryDirection.Credit, 1000, "BRL")) with
        {
            IdempotencyKey = new string('A', 257)
        };

        ValidationResult result = await _validator.ValidateAsync(command);

        result.Errors.Should().Contain(error =>
            error.PropertyName == nameof(command.IdempotencyKey));
    }

    [Fact]
    public async Task Validate_WhenTypeIsInvalid_ReturnsTypeError()
    {
        CreateTransactionCommand command = CreateCommand(
            new(Guid.NewGuid(), EntryDirection.Debit, 1000, "BRL"),
            new(Guid.NewGuid(), EntryDirection.Credit, 1000, "BRL")) with
        {
            Type = (TransactionType)999
        };

        ValidationResult result = await _validator.ValidateAsync(command);

        result.Errors.Should().Contain(error => error.PropertyName == nameof(command.Type));
    }

    [Fact]
    public async Task Validate_WhenEntriesAreUnbalanced_ReturnsError()
    {
        CreateTransactionCommand command = CreateCommand(
            new(Guid.NewGuid(), EntryDirection.Debit, 1000, "BRL"),
            new(Guid.NewGuid(), EntryDirection.Credit, 999, "BRL"));

        ValidationResult result = await _validator.ValidateAsync(command);

        result.Errors.Should().Contain(error => error.PropertyName == nameof(command.Entries));
    }

    [Fact]
    public async Task Validate_WhenCurrenciesDiffer_ReturnsError()
    {
        CreateTransactionCommand command = CreateCommand(
            new(Guid.NewGuid(), EntryDirection.Debit, 1000, "BRL"),
            new(Guid.NewGuid(), EntryDirection.Credit, 1000, "USD"));

        ValidationResult result = await _validator.ValidateAsync(command);

        result.Errors.Should().Contain(error => error.PropertyName == nameof(command.Entries));
    }

    [Fact]
    public async Task Validate_WhenThereAreFewerThanTwoEntries_ReturnsError()
    {
        CreateTransactionCommand command = CreateCommand(
            new CreateTransactionEntryCommand(
                Guid.NewGuid(),
                EntryDirection.Debit,
                1000,
                "BRL"));

        ValidationResult result = await _validator.ValidateAsync(command);

        result.Errors.Should().Contain(error => error.PropertyName == nameof(command.Entries));
    }

    [Fact]
    public async Task Validate_WhenEntriesAreNull_ReturnsEntriesError()
    {
        CreateTransactionCommand command = new(
            $"unit:{Guid.NewGuid()}",
            TransactionType.PixIn,
            null,
            null,
            null!);

        ValidationResult result = await _validator.ValidateAsync(command);

        result.Errors.Should().Contain(error => error.PropertyName == nameof(command.Entries));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Validate_WhenAmountIsNotPositive_ReturnsError(decimal amount)
    {
        CreateTransactionCommand command = CreateCommand(
            new(Guid.NewGuid(), EntryDirection.Debit, amount, "BRL"),
            new(Guid.NewGuid(), EntryDirection.Credit, amount, "BRL"));

        ValidationResult result = await _validator.ValidateAsync(command);

        result.Errors.Should().Contain(error => error.PropertyName.Contains(nameof(command.Entries)));
    }

    [Fact]
    public async Task Validate_WhenAmountHasMoreThanTwoDecimalPlaces_ReturnsError()
    {
        CreateTransactionCommand command = CreateCommand(
            new(Guid.NewGuid(), EntryDirection.Debit, 100.123m, "BRL"),
            new(Guid.NewGuid(), EntryDirection.Credit, 100.123m, "BRL"));

        ValidationResult result = await _validator.ValidateAsync(command);

        result.Errors.Should().Contain(error => error.PropertyName.Contains(nameof(command.Entries)));
    }

    [Fact]
    public async Task Validate_WhenAmountHasTwoDecimalPlaces_ReturnsNoErrors()
    {
        CreateTransactionCommand command = CreateCommand(
            new(Guid.NewGuid(), EntryDirection.Debit, 150.50m, "BRL"),
            new(Guid.NewGuid(), EntryDirection.Credit, 150.50m, "BRL"));

        ValidationResult result = await _validator.ValidateAsync(command);

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task Validate_WhenEntryAccountIdIsEmpty_ReturnsEntryError()
    {
        CreateTransactionCommand command = CreateCommand(
            new(Guid.Empty, EntryDirection.Debit, 1000, "BRL"),
            new(Guid.NewGuid(), EntryDirection.Credit, 1000, "BRL"));

        ValidationResult result = await _validator.ValidateAsync(command);

        result.Errors.Should().Contain(error => error.PropertyName.Contains(nameof(command.Entries)));
    }

    [Fact]
    public async Task Validate_WhenEntryDirectionIsInvalid_ReturnsEntryError()
    {
        CreateTransactionCommand command = CreateCommand(
            new(Guid.NewGuid(), (EntryDirection)999, 1000, "BRL"),
            new(Guid.NewGuid(), EntryDirection.Credit, 1000, "BRL"));

        ValidationResult result = await _validator.ValidateAsync(command);

        result.Errors.Should().Contain(error => error.PropertyName.Contains(nameof(command.Entries)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("BR")]
    [InlineData("brl")]
    [InlineData("B1L")]
    public async Task Validate_WhenEntryCurrencyIsInvalid_ReturnsEntryError(string currency)
    {
        CreateTransactionCommand command = CreateCommand(
            new(Guid.NewGuid(), EntryDirection.Debit, 1000, currency),
            new(Guid.NewGuid(), EntryDirection.Credit, 1000, currency));

        ValidationResult result = await _validator.ValidateAsync(command);

        result.Errors.Should().Contain(error => error.PropertyName.Contains(nameof(command.Entries)));
    }

    [Fact]
    public async Task Validate_WhenLargeAmountsAreBalanced_ReturnsNoErrors()
    {
        CreateTransactionCommand command = CreateCommand(
            new(Guid.NewGuid(), EntryDirection.Debit, long.MaxValue, "BRL"),
            new(Guid.NewGuid(), EntryDirection.Credit, long.MaxValue, "BRL"));

        ValidationResult result = await _validator.ValidateAsync(command);

        result.IsValid.Should().BeTrue();
    }

    private static CreateTransactionCommand CreateCommand(
        params CreateTransactionEntryCommand[] entries) =>
        new(
            $"unit:{Guid.NewGuid()}",
            TransactionType.PixIn,
            null,
            null,
            entries);
}
