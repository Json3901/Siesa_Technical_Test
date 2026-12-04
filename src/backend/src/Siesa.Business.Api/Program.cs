using Scalar.AspNetCore;
using Siesa.Business.Api.Endpoints.Catalog;
using Siesa.Business.Api.ErrorHandling;
using Siesa.Business.Application;
using Siesa.Business.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<AppExceptionHandler>();
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
    await app.Services.MigrateDatabaseAsync();
}

app.MapHealthChecks("/api/health");
app.MapProductEndpoints();
app.MapPartnerEndpoints();

await app.RunAsync();

/// <summary>
/// Exposed for <c>WebApplicationFactory</c> in the integration tests.
/// </summary>
public partial class Program;
