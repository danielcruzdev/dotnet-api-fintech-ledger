using ErrorOr;

namespace FintechLedger.Api.Common.Extensions;

public static class ResultExtensions
{
    public static IResult ToApiResult<T>(this ErrorOr<T> result) =>
        result.Match<IResult>(
            value => Results.Ok(value),
            ToProblemResult);

    public static IResult ToCreatedResult<T>(this ErrorOr<T> result, string uri) =>
        result.Match<IResult>(
            value => Results.Created(uri, value),
            ToProblemResult);

    private static IResult ToProblemResult(List<Error> errors)
    {
        ErrorType errorType = errors[0].Type;

        return errorType == ErrorType.Validation
            ? ToValidationProblem(errors)
            : ToProblem(errors, errorType);
    }

    private static IResult ToValidationProblem(List<Error> errors)
    {
        Dictionary<string, string[]> validationErrors = errors
            .Where(error => error.Type == ErrorType.Validation)
            .GroupBy(error => error.Code)
            .ToDictionary(
                group => group.Key,
                group => group.Select(error => error.Description).ToArray());

        return Results.ValidationProblem(
            validationErrors,
            detail: "One or more validation errors occurred.",
            type: ProblemType(StatusCodes.Status400BadRequest),
            title: "Bad Request");
    }

    private static IResult ToProblem(List<Error> errors, ErrorType errorType)
    {
        (int statusCode, string title) = errorType switch
        {
            ErrorType.NotFound => (StatusCodes.Status404NotFound, "Not Found"),
            ErrorType.Conflict => (StatusCodes.Status409Conflict, "Conflict"),
            ErrorType.Failure => (StatusCodes.Status422UnprocessableEntity, "Unprocessable Entity"),
            ErrorType.Unexpected => (StatusCodes.Status500InternalServerError, "Internal Server Error"),
            _ => (StatusCodes.Status500InternalServerError, "Internal Server Error")
        };

        Dictionary<string, object?> extensions = new()
        {
            ["errorCodes"] = errors.Select(error => error.Code).ToArray()
        };

        return Results.Problem(
            detail: errors[0].Description,
            statusCode: statusCode,
            title: title,
            type: ProblemType(statusCode),
            extensions: extensions);
    }

    private static string ProblemType(int statusCode) => $"https://httpstatuses.com/{statusCode}";
}
