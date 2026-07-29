using HealthChecks.UI.Client;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Scalar.AspNetCore;
using Serilog;
using Serilog.Formatting.Json;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, logger) => logger
    .ReadFrom.Configuration(context.Configuration)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Application", builder.Environment.ApplicationName)
    .WriteTo.Console(new JsonFormatter(renderMessage: true)));

// ─── YARP REVERSE PROXY ───────────────────────────────────────────────────────
builder.Services
    .AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

// Gateway-level health check (liveness only — no DB to check here)
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseSerilogRequestLogging();

app.UseDefaultFiles();
app.UseStaticFiles();

// Interactive API reference backed by wwwroot/openapi/v1.json.
app.MapScalarApiReference();

app.MapReverseProxy();

// /healthz — raw JSON (polled by each downstream service's own dashboard)
app.MapHealthChecks("/healthz", new HealthCheckOptions
{
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});

// /health-ui — custom dashboard that polls all downstream /healthz endpoints
app.MapGet("/health-ui", (IWebHostEnvironment environment) =>
{
    var dashboardPath = Path.Combine(environment.WebRootPath, "health-ui.html");
    return Results.File(dashboardPath, "text/html");
});

app.MapGet("/health", () => Results.Ok(new
{
    service   = "Gateway.API",
    status    = "healthy",
    dashboard = "http://localhost:5000/health-ui",
    time      = DateTime.UtcNow
}));

app.Run();
