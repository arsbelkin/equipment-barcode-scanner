using EquipmentScanner.Infrastructure.Contexts;
using EquipmentScanner.Infrastructure.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();

var connectionString = builder.Configuration.GetConnectionString("EquipmentScanner")
    ?? throw new InvalidOperationException(
        "Set ConnectionStrings:EquipmentScanner in appsettings.Development.json or provide " +
        "the ConnectionStrings__EquipmentScanner environment variable.");

builder.Services.AddDbContext<EquipmentScannerDbContext>(options =>
    options.UseNpgsql(connectionString));
builder.Services.AddHealthChecks()
    .AddCheck<PostgresHealthCheck>("postgres");

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health/db");

app.Run();
