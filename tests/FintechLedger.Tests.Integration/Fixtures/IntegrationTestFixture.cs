using FintechLedger.Api.Database;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.PostgreSql;

namespace FintechLedger.Tests.Integration.Fixtures;

public sealed class IntegrationTestFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17")
        .WithDatabase("fintechledger")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    public HttpClient Client { get; private set; } = null!;

    Task IAsyncLifetime.InitializeAsync() => InitializeFixtureAsync();

    Task IAsyncLifetime.DisposeAsync() => DisposeFixtureAsync();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Database", _database.GetConnectionString());

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<FintechLedgerDbContext>>();
            services.RemoveAll<FintechLedgerDbContext>();

            services.AddDbContext<FintechLedgerDbContext>(
                options => options.UseNpgsql(
                    _database.GetConnectionString(),
                    npgsqlOptions => npgsqlOptions.ConfigureDataSource(
                        dataSourceBuilder => dataSourceBuilder.EnableDynamicJson())));
        });
    }

    private async Task InitializeFixtureAsync()
    {
        await _database.StartAsync();

        Client = CreateClient();

        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        FintechLedgerDbContext dbContext =
            scope.ServiceProvider.GetRequiredService<FintechLedgerDbContext>();

        await dbContext.Database.MigrateAsync();
    }

    private async Task DisposeFixtureAsync()
    {
        Client?.Dispose();
        await DisposeAsync();
        await _database.DisposeAsync();
    }
}
