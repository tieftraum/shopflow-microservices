using HealthChecks.UI.Client;
using MassTransit;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Notification.API.Consumers;
using Notification.API.Data;
using Notification.API.Services.Abstractions;
using Notification.API.Services.Implementations;
using Serilog;
using Serilog.Formatting.Json;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, logger) => logger
    .ReadFrom.Configuration(context.Configuration)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Application", builder.Environment.ApplicationName)
    .WriteTo.Console(new JsonFormatter(renderMessage: true)));

// ──────────────────────────────────────────────────────────────
// 1. DATABASE — Private SQLite for Notification.API
// ──────────────────────────────────────────────────────────────
builder.Services.AddDbContext<NotificationDbContext>(opt =>
    opt.UseSqlite(builder.Configuration.GetConnectionString("Database")
                  ?? "Data Source=notifications.db"));

// ──────────────────────────────────────────────────────────────
// 2. NOTIFICATION SERVICES
//    These are the simulated email/SMS providers.
//    To use a real provider, swap SimulatedEmailSender for e.g. SendGridEmailSender
//    — nothing else needs to change.
// ──────────────────────────────────────────────────────────────
builder.Services.AddScoped<IEmailSender, SimulatedEmailSender>();
builder.Services.AddScoped<ISmsSender, SimulatedSmsSender>();

// ──────────────────────────────────────────────────────────────
// 3. MASSTRANSIT + RABBITMQ
//    Notification.API is a CONSUMER only. Subscribes to OrderPlaced.
// ──────────────────────────────────────────────────────────────
builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<OrderPlacedConsumer>();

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

builder.Services.AddHealthChecks()
    .AddDbContextCheck<NotificationDbContext>("notifications-database", tags: ["database", "ready"]);

builder.Services.AddControllers();

var app = builder.Build();

app.UseSerilogRequestLogging();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<NotificationDbContext>();
    db.Database.EnsureCreated();
}

app.MapControllers();
app.MapHealthChecks("/healthz", new HealthCheckOptions
{
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});
app.MapGet("/health", () => Results.Ok(new { service = "Notification.API", status = "healthy", time = DateTime.UtcNow }));

app.Run();
