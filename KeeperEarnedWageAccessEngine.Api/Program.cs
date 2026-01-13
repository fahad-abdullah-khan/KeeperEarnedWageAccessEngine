using Microsoft.Extensions.Logging;
using KeeperEarnedWageAccessEngine.Repositories;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();

// Configure logging
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.SetMinimumLevel(LogLevel.Information);

// Register repository as singleton (shared state across requests)
builder.Services.AddSingleton<IEwaRepository>(serviceProvider =>
{
    var logger = serviceProvider.GetRequiredService<ILogger<InMemoryEwaRepository>>();
    return new InMemoryEwaRepository(logger);
});

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();

// Make Program class accessible for testing
namespace KeeperEarnedWageAccessEngine.Api
{
    public partial class Program { }
}
