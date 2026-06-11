using System.Text.Json;
using ErrorOr;
using FintechLedger.Api.Common.Extensions;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace FintechLedger.Tests.Unit.Common.Extensions;

public sealed class ResultExtensionsTests
{
    [Fact]
    public async Task ToApiResult_WhenSuccessful_ReturnsOkWithValue()
    {
        ErrorOr<TestResponse> result = new TestResponse("value");

        HttpResponse response = await ExecuteAsync(result.ToApiResult());

        response.StatusCode.Should().Be(StatusCodes.Status200OK);
        JsonDocument body = await ReadBodyAsync(response);
        body.RootElement.GetProperty("value").GetString().Should().Be("value");
    }

    [Fact]
    public async Task ToCreatedResult_WhenSuccessful_ReturnsCreatedWithLocation()
    {
        ErrorOr<TestResponse> result = new TestResponse("value");

        HttpResponse response = await ExecuteAsync(result.ToCreatedResult("/api/v1/resources/1"));

        response.StatusCode.Should().Be(StatusCodes.Status201Created);
        response.Headers.Location.ToString().Should().Be("/api/v1/resources/1");
    }

    [Fact]
    public async Task ToApiResult_WhenValidationErrors_ReturnsValidationProblem()
    {
        ErrorOr<TestResponse> result = new List<Error>
        {
            Error.Validation("name", "Name is required."),
            Error.Validation("name", "Name must be shorter.")
        };

        HttpResponse response = await ExecuteAsync(result.ToApiResult());

        response.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        JsonDocument body = await ReadBodyAsync(response);
        JsonElement root = body.RootElement;
        root.GetProperty("type").GetString().Should().Be("https://httpstatuses.com/400");
        root.GetProperty("title").GetString().Should().Be("Bad Request");
        root.GetProperty("status").GetInt32().Should().Be(StatusCodes.Status400BadRequest);
        root.GetProperty("detail").GetString().Should().NotBeNullOrWhiteSpace();
        root.GetProperty("errors").GetProperty("name").GetArrayLength().Should().Be(2);
    }

    [Theory]
    [MemberData(nameof(ProblemMappings))]
    public async Task ToApiResult_WhenError_ReturnsExpectedProblemDetails(
        Error error,
        int expectedStatus,
        string expectedTitle)
    {
        ErrorOr<TestResponse> result = error;

        HttpResponse response = await ExecuteAsync(result.ToApiResult());

        response.StatusCode.Should().Be(expectedStatus);
        JsonDocument body = await ReadBodyAsync(response);
        JsonElement root = body.RootElement;
        root.GetProperty("type").GetString().Should().Be($"https://httpstatuses.com/{expectedStatus}");
        root.GetProperty("title").GetString().Should().Be(expectedTitle);
        root.GetProperty("status").GetInt32().Should().Be(expectedStatus);
        root.GetProperty("detail").GetString().Should().Be(error.Description);
        root.GetProperty("errorCodes")[0].GetString().Should().Be(error.Code);
    }

    public static TheoryData<Error, int, string> ProblemMappings =>
        new()
        {
            { Error.NotFound("resource.not_found", "Resource not found."), 404, "Not Found" },
            { Error.Conflict("resource.conflict", "Resource conflict."), 409, "Conflict" },
            { Error.Failure("resource.failure", "Business rule failed."), 422, "Unprocessable Entity" },
            { Error.Unexpected("resource.unexpected", "Unexpected error."), 500, "Internal Server Error" }
        };

    private static async Task<HttpResponse> ExecuteAsync(IResult result)
    {
        ServiceProvider services = new ServiceCollection()
            .AddLogging()
            .BuildServiceProvider();

        DefaultHttpContext context = new()
        {
            RequestServices = services,
            Response =
            {
                Body = new MemoryStream()
            }
        };

        await result.ExecuteAsync(context);
        context.Response.Body.Position = 0;

        return context.Response;
    }

    private static async Task<JsonDocument> ReadBodyAsync(HttpResponse response) =>
        await JsonDocument.ParseAsync(response.Body);

    private sealed record TestResponse(string Value);
}
