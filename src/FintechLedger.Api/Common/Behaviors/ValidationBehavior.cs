using ErrorOr;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using System.Reflection;

namespace FintechLedger.Api.Common.Behaviors;

public sealed class ValidationBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
    where TResponse : IErrorOr
{
    private static readonly MethodInfo FromErrorsMethod = ResolveFromErrorsMethod();

    private readonly IValidator<TRequest>[] _validators;

    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
    {
        _validators = validators.ToArray();
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (_validators.Length == 0)
        {
            return await next(cancellationToken);
        }

        ValidationResult[] validationResults = await Task.WhenAll(
            _validators.Select(validator =>
                validator.ValidateAsync(new ValidationContext<TRequest>(request), cancellationToken)));

        List<Error> errors = validationResults
            .SelectMany(result => result.Errors)
            .Where(failure => failure is not null)
            .Select(failure => Error.Validation(failure.PropertyName, failure.ErrorMessage))
            .ToList();

        return errors.Count == 0
            ? await next(cancellationToken)
            : CreateErrorResponse(errors);
    }

    private static TResponse CreateErrorResponse(List<Error> errors) =>
        (TResponse)FromErrorsMethod.Invoke(null, [errors])!;

    private static MethodInfo ResolveFromErrorsMethod()
    {
        Type responseType = typeof(TResponse);

        if (!responseType.IsGenericType
            || responseType.GetGenericTypeDefinition() != typeof(ErrorOr<>))
        {
            throw new InvalidOperationException(
                $"{nameof(ValidationBehavior<TRequest, TResponse>)} requires an ErrorOr<T> response.");
        }

        MethodInfo method = typeof(ErrorOrFactory)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Single(candidate =>
                candidate.Name == nameof(ErrorOrFactory.From)
                && candidate.IsGenericMethodDefinition
                && candidate.GetParameters() is [{ ParameterType: Type parameterType }]
                && parameterType == typeof(List<Error>));

        return method.MakeGenericMethod(responseType.GetGenericArguments()[0]);
    }
}
