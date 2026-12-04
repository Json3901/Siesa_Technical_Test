using System.Text.Json.Serialization;
using Scalar.AspNetCore;
using Siesa.Business.Api.Endpoints.Catalog;
using Siesa.Business.Api.Endpoints.Inventory;
using Siesa.Business.Api.Endpoints.Purchasing;
using Siesa.Business.Api.Endpoints.Sales;
using Siesa.Business.Api.ErrorHandling;
using Siesa.Business.Api.Seeding;
using Siesa.Business.Application;
using Siesa.Business.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<AppExceptionHandler>();
builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
    await app.Services.MigrateDatabaseAsync();
    await DemoDataSeeder.SeedAsync(app.Services);
}

app.MapHealthChecks("/api/health");
app.MapProductEndpoints();
app.MapPartnerEndpoints();
app.MapInventoryEndpoints();
app.MapInventoryAdjustmentEndpoints();
app.MapPurchaseEndpoints();
app.MapSaleEndpoints();

await app.RunAsync();

/// <summary>
/// Exposed for <c>WebApplicationFactory</c> in the integration tests.
/// </summary>
public partial class Program;
