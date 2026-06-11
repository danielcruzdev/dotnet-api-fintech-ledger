using ErrorOr;
using FintechLedger.Api.Common.Behaviors;
using FluentAssertions;
using FluentValidation;
using MediatR;

namespace FintechLedger.Tests.Unit.Common.Behaviors;

public sealed class ValidationBehaviorTests
{
    [Fact]
    public async Task Handle_WhenNoValidators_ForwardsToHandler()
    {
        ValidationBehavior<TestCommand, ErrorOr<TestResponse>> behavior = new([]);
        bool handlerCalled = false;

        ErrorOr<TestResponse> result = await behavior.Handle(
            new TestCommand("valid"),
            _ =>
            {
                handlerCalled = true;
                return Task.FromResult<ErrorOr<TestResponse>>(new TestResponse("handled"));
            },
            CancellationToken.None);

        handlerCalled.Should().BeTrue();
        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be("handled");
    }

    [Fact]
    public async Task Handle_WhenValidationSucceeds_ForwardsToHandler()
    {
        ValidationBehavior<TestCommand, ErrorOr<TestResponse>> behavior =
            new([new TestCommandValidator()]);
        bool handlerCalled = false;

        ErrorOr<TestResponse> result = await behavior.Handle(
            new TestCommand("valid"),
            _ =>
            {
                handlerCalled = true;
                return Task.FromResult<ErrorOr<TestResponse>>(new TestResponse("handled"));
            },
            CancellationToken.None);

        handlerCalled.Should().BeTrue();
        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_WhenValidationFails_ReturnsErrorsWithoutCallingHandler()
    {
        ValidationBehavior<TestCommand, ErrorOr<TestResponse>> behavior =
            new([new TestCommandValidator(), new SecondTestCommandValidator()]);
        bool handlerCalled = false;

        ErrorOr<TestResponse> result = await behavior.Handle(
            new TestCommand(string.Empty),
            _ =>
            {
                handlerCalled = true;
                return Task.FromResult<ErrorOr<TestResponse>>(new TestResponse("handled"));
            },
            CancellationToken.None);

        handlerCalled.Should().BeFalse();
        result.IsError.Should().BeTrue();
        result.Errors.Should().HaveCount(2);
        result.Errors.Should().AllSatisfy(error => error.Type.Should().Be(ErrorType.Validation));
        result.Errors.Should().Contain(error => error.Code == nameof(TestCommand.Name));
    }

    private sealed record TestCommand(string Name) : IRequest<ErrorOr<TestResponse>>;

    private sealed record TestResponse(string Value);

    private sealed class TestCommandValidator : AbstractValidator<TestCommand>
    {
        public TestCommandValidator()
        {
            RuleFor(command => command.Name)
                .NotEmpty()
                .WithMessage("Name is required.");
        }
    }

    private sealed class SecondTestCommandValidator : AbstractValidator<TestCommand>
    {
        public SecondTestCommandValidator()
        {
            RuleFor(command => command.Name)
                .MinimumLength(3)
                .WithMessage("Name must contain at least three characters.");
        }
    }
}
