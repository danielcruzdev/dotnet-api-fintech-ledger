using System.Text.Json;
using FintechLedger.Api.Common.Middleware;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FintechLedger.Tests.Unit.Common.Middleware;

public sealed class GlobalExceptionHandlerTests
{
    [Fact]
    public async Task TryHandleAsync_WhenExceptionOccurs_ReturnsSafeProblemDetailsAndLogsException()
    {
        ServiceProvider services = new ServiceCollection()
            .AddOptions()
            .AddLogging()
            .AddProblemDetails()
            .BuildServiceProvider();

        TestLogger logger = new();
        GlobalExceptionHandler handler = new(
            logger,
            services.GetRequiredService<IProblemDetailsService>());

        DefaultHttpContext context = new()
        {
            RequestServices = services,
            TraceIdentifier = "trace-123",
            Response =
            {
                Body = new MemoryStream()
            }
        };

        context.Request.Method = HttpMethods.Get;
        context.Request.Path = "/api/v1/test";

        InvalidOperationException exception = new("Sensitive exception details.");

        bool handled = await handler.TryHandleAsync(context, exception, CancellationToken.None);

        handled.Should().BeTrue();
        context.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
        context.Response.ContentType.Should().StartWith("application/problem+json");
        logger.Exception.Should().BeSameAs(exception);

        context.Response.Body.Position = 0;
        JsonDocument body = await JsonDocument.ParseAsync(context.Response.Body);
        JsonElement root = body.RootElement;

        root.GetProperty("type").GetString().Should().Be("https://httpstatuses.com/500");
        root.GetProperty("title").GetString().Should().Be("Internal Server Error");
        root.GetProperty("status").GetInt32().Should().Be(StatusCodes.Status500InternalServerError);
        root.GetProperty("detail").GetString().Should().Be("An unexpected error occurred.");
        root.GetProperty("instance").GetString().Should().Be("/api/v1/test");
        root.GetProperty("traceId").GetString().Should().Be("trace-123");
        root.ToString().Should().NotContain(exception.Message);
        root.ToString().Should().NotContain(nameof(InvalidOperationException));
    }

    private sealed class TestLogger : ILogger<GlobalExceptionHandler>
    {
        public Exception? Exception { get; private set; }

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull =>
            null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Exception = exception;
        }
    }
}
