using FintechLedger.Api.Database;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FintechLedger.Tests.Integration.Fixtures;

public sealed class IntegrationTestFixtureTests(IntegrationTestFixture fixture)
    : IntegrationTest(fixture)
{
    [Fact]
    public async Task Fixture_UsesMigratedPostgreSqlDatabase()
    {
        await using AsyncServiceScope scope = CreateScope();
        FintechLedgerDbContext dbContext =
            scope.ServiceProvider.GetRequiredService<FintechLedgerDbContext>();

        dbContext.Database.ProviderName.Should().Be("Npgsql.EntityFrameworkCore.PostgreSQL");
        (await dbContext.Database.GetAppliedMigrationsAsync()).Should().NotBeEmpty();
        (await dbContext.Accounts.CountAsync()).Should().BeGreaterThanOrEqualTo(3);
    }
}
