using System.Diagnostics;
using System.Text.Json.Serialization;
using Asp.Versioning;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using ReferenceApp.Api.Auth;
using ReferenceApp.Api.Endpoints;
using ReferenceApp.Api.ErrorHandling;
using ReferenceApp.Api.RateLimiting;
using ReferenceApp.Application;
using ReferenceApp.Infrastructure;
using ReferenceApp.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// <snippet:api-problem-details-setup>
builder.Services.AddProblemDetails(o => o.CustomizeProblemDetails = ctx =>
    ctx.ProblemDetails.Extensions.TryAdd("traceId", Activity.Current?.Id ?? ctx.HttpContext.TraceIdentifier));
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddValidation(); // .NET 10 built-in Minimal API validation -> 400 ValidationProblemDetails
// </snippet:api-problem-details-setup>

builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// <snippet:api-versioning-openapi-setup>
builder.Services
    .AddApiVersioning(o =>
    {
        o.DefaultApiVersion = new ApiVersion(1, 0);
        o.ReportApiVersions = true;
        o.ApiVersionReader = new UrlSegmentApiVersionReader();
    })
    .AddApiExplorer(o =>
    {
        o.GroupNameFormat = "'v'VVV";
        o.SubstituteApiVersionInUrl = true;
    })
    .AddOpenApi(); // one OpenAPI document per API version
// </snippet:api-versioning-openapi-setup>

builder.Services.AddApiAuthentication(builder.Configuration);
builder.Services.AddApiRateLimiting(builder.Configuration);
builder.Services.AddApplication().AddInfrastructure(builder.Configuration);

// <snippet:api-health-checks-setup>
builder.Services.AddHealthChecks()
    .AddDbContextCheck<OrderingDbContext>(tags: ["ready"]); // MassTransit adds its bus check with the "ready" tag
// </snippet:api-health-checks-setup>

var app = builder.Build();

// <snippet:api-pipeline>
app.UseExceptionHandler(); // unhandled exceptions -> ProblemDetails 500, never a stack trace
app.UseStatusCodePages();   // empty 4xx/5xx bodies (401, 404, 429) -> ProblemDetails
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

if (app.Configuration.GetValue<bool>("OpenApi:Enabled"))
{
    app.MapOpenApi().WithDocumentPerVersion().AllowAnonymous();
}

app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = c => c.Tags.Contains("ready") }).AllowAnonymous();
app.MapOrdersEndpoints();
// </snippet:api-pipeline>

await app.RunAsync();

/// <summary>Entry point; partial so WebApplicationFactory&lt;Program&gt; can reference it.</summary>
public partial class Program;
