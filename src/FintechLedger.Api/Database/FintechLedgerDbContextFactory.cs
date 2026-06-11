using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace FintechLedger.Api.Database;

public sealed class FintechLedgerDbContextFactory : IDesignTimeDbContextFactory<FintechLedgerDbContext>
{
    public FintechLedgerDbContext CreateDbContext(string[] args)
    {
        string basePath = Directory.GetCurrentDirectory();

        IConfiguration configuration = new ConfigurationBuilder()
            .SetBasePath(basePath)
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        string connectionString = configuration.GetConnectionString("Database")
            ?? throw new InvalidOperationException(
                "Connection string 'Database' is required. Set ConnectionStrings__Database.");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Connection string 'Database' is required. Set ConnectionStrings__Database.");
        }

        DbContextOptions<FintechLedgerDbContext> options =
            new DbContextOptionsBuilder<FintechLedgerDbContext>()
                .UseNpgsql(
                    connectionString,
                    npgsqlOptions => npgsqlOptions.ConfigureDataSource(
                        dataSourceBuilder => dataSourceBuilder.EnableDynamicJson()))
                .Options;

        return new FintechLedgerDbContext(options);
    }
}
