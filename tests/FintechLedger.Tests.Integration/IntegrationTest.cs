using FintechLedger.Tests.Integration.Fixtures;
using Microsoft.Extensions.DependencyInjection;

namespace FintechLedger.Tests.Integration;

public abstract class IntegrationTest(IntegrationTestFixture fixture)
    : IClassFixture<IntegrationTestFixture>
{
    protected HttpClient Client => fixture.Client;

    protected AsyncServiceScope CreateScope() => fixture.Services.CreateAsyncScope();
}
