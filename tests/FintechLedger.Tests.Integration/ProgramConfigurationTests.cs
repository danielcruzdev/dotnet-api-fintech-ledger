using System.Net;
using System.Text.Json;
using FintechLedger.Tests.Integration.Fixtures;
using FluentAssertions;

namespace FintechLedger.Tests.Integration;

public sealed class ProgramConfigurationTests(IntegrationTestFixture fixture)
    : IntegrationTest(fixture)
{
    [Fact]
    public async Task OpenApi_ReturnsDocumentWithRegisteredRoutes()
    {
        HttpResponseMessage response = await Client.GetAsync("/openapi/v1.json");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        string content = await response.Content.ReadAsStringAsync();
        using JsonDocument document = JsonDocument.Parse(content);
        JsonElement paths = document.RootElement.GetProperty("paths");

        paths.TryGetProperty("/api/v1/accounts", out _).Should().BeTrue();
        paths.TryGetProperty("/api/v1/transactions", out _).Should().BeTrue();
        paths.TryGetProperty("/api/v1/transactions/{id}/void", out _).Should().BeTrue();
    }

    [Fact]
    public async Task Scalar_ReturnsInteractiveApiReference()
    {
        HttpResponseMessage response = await Client.GetAsync("/scalar");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.Should().Be("text/html");
        string content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("Fintech Ledger API");
    }
}
