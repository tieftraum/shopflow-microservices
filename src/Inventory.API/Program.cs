using HealthChecks.UI.Client;
using Inventory.API.Consumers;
using Inventory.API.Data;
using MassTransit;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Serilog.Formatting.Json;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, logger) => logger
    .ReadFrom.Configuration(context.Configuration)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Application", builder.Environment.ApplicationName)
    .WriteTo.Console(new JsonFormatter(renderMessage: true)));

// ──────────────────────────────────────────────────────────────
// 1. DATABASE — Private SQLite for Inventory.API
// ──────────────────────────────────────────────────────────────
builder.Services.AddDbContext<InventoryDbContext>(opt =>
    opt.UseSqlite(builder.Configuration.GetConnectionString("Database")
                  ?? "Data Source=inventory.db"));

// ──────────────────────────────────────────────────────────────
// 2. MASSTRANSIT + RABBITMQ
//    Inventory.API is a CONSUMER only. It subscribes to OrderPlaced.
//    MassTransit will auto-create a durable queue in RabbitMQ for this service.
// ──────────────────────────────────────────────────────────────
builder.Services.AddMassTransit(x =>
{
    // Register our consumer
    x.AddConsumer<OrderPlacedConsumer>();

    x.UsingRabbitMq((ctx, cfg) =>
    {
        cfg.Host(builder.Configuration["RabbitMQ:Host"] ?? "localhost", "/", h =>
        {
            h.Username(builder.Configuration["RabbitMQ:Username"] ?? "guest");
            h.Password(builder.Configuration["RabbitMQ:Password"] ?? "guest");
        });

        // Auto-configure endpoints — creates a queue named after the consumer
        // and binds it to the OrderPlaced exchange in RabbitMQ
        cfg.ConfigureEndpoints(ctx);
    });
});

builder.Services.AddHealthChecks()
    .AddDbContextCheck<InventoryDbContext>("inventory-database", tags: ["database", "ready"]);

builder.Services.AddControllers();

var app = builder.Build();

app.UseSerilogRequestLogging();

// Apply migrations / ensure DB exists with seed data
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
    db.Database.EnsureCreated();
}

app.MapControllers();
app.MapHealthChecks("/healthz", new HealthCheckOptions
{
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});
app.MapGet("/health", () => Results.Ok(new { service = "Inventory.API", status = "healthy", time = DateTime.UtcNow }));

app.Run();
