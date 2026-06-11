using Carter;
using FintechLedger.Api.Common.Behaviors;
using FintechLedger.Api.Common.Middleware;
using FintechLedger.Api.Database;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

string connectionString = builder.Configuration.GetConnectionString("Database")
    ?? throw new InvalidOperationException(
        "Connection string 'Database' is required. Set ConnectionStrings__Database.");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Connection string 'Database' is required. Set ConnectionStrings__Database.");
}

builder.Services.AddDbContext<FintechLedgerDbContext>(
    options => options.UseNpgsql(
        connectionString,
        npgsqlOptions => npgsqlOptions.ConfigureDataSource(
            dataSourceBuilder => dataSourceBuilder.EnableDynamicJson())));
builder.Services.AddOpenApi();
builder.Services.AddMediatR(configuration =>
{
    configuration.RegisterServicesFromAssemblyContaining<Program>();
    configuration.AddOpenBehavior(typeof(ValidationBehavior<,>));
});
builder.Services.AddValidatorsFromAssemblyContaining<Program>();
builder.Services.AddCarter();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseExceptionHandler();
app.MapOpenApi();
app.MapScalarApiReference(options =>
{
    options.WithTitle("Fintech Ledger API");
});
app.MapCarter();

if (app.Environment.IsDevelopment())
{
    await using AsyncServiceScope scope = app.Services.CreateAsyncScope();
    FintechLedgerDbContext dbContext =
        scope.ServiceProvider.GetRequiredService<FintechLedgerDbContext>();

    await dbContext.Database.MigrateAsync();
}

app.Run();

public partial class Program;
