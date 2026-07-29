using HealthChecks.UI.Client;
using MassTransit;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Order.API.Data;
using Serilog;
using Serilog.Formatting.Json;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, logger) => logger
    .ReadFrom.Configuration(context.Configuration)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Application", builder.Environment.ApplicationName)
    .WriteTo.Console(new JsonFormatter(renderMessage: true)));

// ──────────────────────────────────────────────────────────────
// 1. DATABASE — SQLite, private to this service only
// ──────────────────────────────────────────────────────────────
builder.Services.AddDbContext<OrderDbContext>(opt =>
    opt.UseSqlite(builder.Configuration.GetConnectionString("Database")
                  ?? "Data Source=orders.db"));

// ──────────────────────────────────────────────────────────────
// 2. MASSTRANSIT + RABBITMQ
//    This configures MassTransit to use RabbitMQ as the transport.
//    Order.API only PUBLISHES events — it has no consumers.
// ──────────────────────────────────────────────────────────────
builder.Services.AddMassTransit(x =>
{
    // No consumers here — Order.API is a pure publisher
    x.UsingRabbitMq((ctx, cfg) =>
    {
        cfg.Host(builder.Configuration["RabbitMQ:Host"] ?? "localhost", "/", h =>
        {
            h.Username(builder.Configuration["RabbitMQ:Username"] ?? "guest");
            h.Password(builder.Configuration["RabbitMQ:Password"] ?? "guest");
        });

        cfg.ConfigureEndpoints(ctx);
    });
});

// ──────────────────────────────────────────────────────────────
// 3. HEALTH CHECKS
//    Checks that the SQLite database is reachable.
//    The /healthz endpoint is consumed by the health dashboard.
// ──────────────────────────────────────────────────────────────
builder.Services.AddHealthChecks()
    .AddDbContextCheck<OrderDbContext>("orders-database",
        tags: ["database", "ready"]);

builder.Services.AddControllers();

var app = builder.Build();

app.UseSerilogRequestLogging();

// Auto-create/migrate the database on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
    db.Database.EnsureCreated();
}

app.MapControllers();

// /healthz — rich JSON format consumed by HealthChecks.UI dashboard
app.MapHealthChecks("/healthz", new HealthCheckOptions
{
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});

// /health — simple human-readable endpoint
app.MapGet("/health", () => Results.Ok(new { service = "Order.API", status = "healthy", time = DateTime.UtcNow }));

app.Run();
