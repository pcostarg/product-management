using ProductManagement.Api;
using ProductManagement.Api.Extensions;
using ProductManagement.Infrastructure;
using Scalar.AspNetCore;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApiServices(builder.Configuration)
    .AddInfrastructure(builder.Configuration);

WebApplication app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
    await app.ApplyMigrationsAndSeedAsync();
}

app.UseHttpsRedirection();
app.UseCors(ApiConstants.CorsPolicyName);

app.MapHealthChecks(ApiConstants.HealthEndpointPath);
app.MapEndpoints();

await app.RunAsync();
