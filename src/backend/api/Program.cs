using EquipmentScanner.Api.Extensions;
using EquipmentScanner.Api.OpenApi;
using EquipmentScanner.Application.Configurations;
using EquipmentScanner.Application.Repositories.Interfaces;
using EquipmentScanner.Application.Services;
using EquipmentScanner.Application.Services.Interfaces;
using EquipmentScanner.Domain.Models;
using EquipmentScanner.Infrastructure.Contexts;
using EquipmentScanner.Infrastructure.HealthChecks;
using EquipmentScanner.Infrastructure.Messaging;
using EquipmentScanner.Infrastructure.Repositories;
using EquipmentScanner.Infrastructure.Storage;
using EquipmentScanner.Workers;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IScanRepository, ScanRepository>();
builder.Services.AddScoped<IScanService, ScanService>();
builder.Services.AddScoped<IEquipmentRepository, EquipmentRepository>();
builder.Services.AddScoped<IEquipmentTypeRepository, EquipmentTypeRepository>();
builder.Services.AddScoped<IProductionObjectRepository, ProductionObjectRepository>();
builder.Services.AddScoped<IEquipmentService, EquipmentService>();
builder.Services.AddScoped<IEquipmentTypeService, EquipmentTypeService>();
builder.Services.AddScoped<IProductionObjectService, ProductionObjectService>();
builder.Services.AddScoped<CatalogAccessService>();
builder.Services.AddScoped<IPhotoStorage, LocalPhotoStorage>();
builder.Services.AddScoped<IScanDispatchService, ScanDispatchService>();
builder.Services.AddScoped<IRecognitionResultService, RecognitionResultService>();
builder.Services.AddSingleton<IRecognitionRequestPublisher, RabbitMqRecognitionRequestPublisher>();
builder.Services.AddHostedService<ScanDispatchWorker>();
builder.Services.AddHostedService<RecognitionResultWorker>();
builder.Services.AddOptions<RecognitionResultOptions>()
    .Bind(builder.Configuration.GetSection(RecognitionResultOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddOptions<RabbitMqOptions>()
    .Bind(builder.Configuration.GetSection(RabbitMqOptions.SectionName))
    .ValidateDataAnnotations()
    .Validate(options => new HashSet<string> { options.RequestQueue, options.ResultQueue, options.FailedResultQueue }.Count == 3,
        "RabbitMQ request, result and failed result queues must be different.")
    .ValidateOnStart();
builder.Services.AddOptions<ScanDispatchOptions>()
    .Bind(builder.Configuration.GetSection(ScanDispatchOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddOptions<PhotoStorageOptions>()
    .Bind(builder.Configuration.GetSection(PhotoStorageOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.Configure<PasswordHasherOptions>(options => options.IterationCount = 220_000);
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddJWTAuthentication(builder.Configuration);

builder.Services.AddDbContext<EquipmentScannerDbContext>((services, options) =>
{
    var configuration = services.GetRequiredService<IConfiguration>();
    var connectionString = configuration.GetConnectionString("EquipmentScanner")
        ?? throw new InvalidOperationException(
            "Set ConnectionStrings:EquipmentScanner in appsettings.Development.json or provide " +
            "the ConnectionStrings__EquipmentScanner environment variable.");
    options.UseNpgsql(connectionString);
});
builder.Services.AddHealthChecks()
    .AddCheck<PostgresHealthCheck>("postgres");

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi(options =>
    options.AddDocumentTransformer<BearerSecuritySchemeTransformer>());

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference().AllowAnonymous();
}

app.UseHttpsRedirection();
app.UseExceptionHandler();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health/db").AllowAnonymous();

app.Run();

public partial class Program
{
}
