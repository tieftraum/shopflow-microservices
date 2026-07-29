# .NET Microservices Demo

An order-processing example built from four .NET services, one Node.js service,
RabbitMQ, MassTransit, SQLite, YARP, and a local Grafana observability stack:

- `Gateway.API` is the public entry point.
- `Order.API` stores orders and publishes `OrderPlaced` events.
- `Inventory.API` consumes events and updates stock.
- `Notification.API` consumes events and records simulated email/SMS messages.
- `Reporting.API` is a Node.js consumer that builds an idempotent analytics read
  model from the same `OrderPlaced` events.

## Debug the entire application in Rider

Docker Desktop must be running and configured to use Linux containers.

1. Open `MicroservicesDemo.slnx` in Rider.
2. Select **Debug - Entire Application** from the run configuration list.
3. Click **Debug** (the bug icon), not Run.

That single shared configuration uses `docker-compose.yml` to build Debug binaries
with PDB files and start RabbitMQ plus all four APIs. Rider attaches its .NET
debugger to the application containers, so breakpoints in the API projects can be
used normally.

The first run can take a few minutes while Docker downloads the .NET and RabbitMQ
images. Source changes require restarting the Debug configuration so the affected
images are rebuilt.

To launch the same stack outside Rider:

```powershell
docker compose up --build
```

To stop it:

```powershell
docker compose down
```

Use `docker compose down --volumes` only when you intentionally want to erase all
RabbitMQ and SQLite data.

## Endpoints

| Component | URL |
|---|---|
| Welcome page | http://localhost:5000 |
| Scalar API client | http://localhost:5000/scalar/v1 |
| Health dashboard | http://localhost:5000/health-ui |
| Order API | http://localhost:5001 |
| Inventory API | http://localhost:5002 |
| Notification API | http://localhost:5003 |
| Reporting API (Node.js) | http://localhost:5004 |
| RabbitMQ management | http://localhost:15672 |
| Grafana logs | http://localhost:3000/d/microservices-logs/microservices-logs |
| Grafana Alloy diagnostics | http://localhost:12345 |
| Loki API | http://localhost:3100/ready |

RabbitMQ uses `guest` / `guest` for local development.
Grafana runs with anonymous Viewer access for this local development stack. The
provisioned **Microservices Logs** dashboard can filter logs by Compose service.
Grafana Alloy discovers this project's Docker containers, collects their structured
stdout/stderr logs, and sends them to Loki. No Grafana Cloud account is required.

All application requests should normally go through the gateway:

```http
POST http://localhost:5000/orders
Content-Type: application/json

{
  "customerName": "John Doe",
  "customerEmail": "john@example.com",
  "customerPhone": "+1-555-123-4567",
  "productId": "PROD-001",
  "quantity": 2,
  "totalAmount": 2499.98
}
```

Other useful routes:

```text
GET http://localhost:5000/orders
GET http://localhost:5000/inventory
GET http://localhost:5000/notifications
GET http://localhost:5000/reports/summary
GET http://localhost:5000/reports/products
GET http://localhost:5000/reports/recent-orders?limit=10
```

## Cross-language event contract

The .NET Order service publishes MassTransit's JSON envelope to the
`Shared.Contracts.Events:OrderPlaced` RabbitMQ exchange. The Node.js reporting
service binds its own durable `reporting-order-placed` queue to that exchange and
reads the envelope's `message` property. It stores only the fields needed for
analytics in its own SQLite database.

The order ID is the reporting table's primary key, so redelivered messages are
idempotent. A message is acknowledged only after the projection is stored.

## Configuration layout

- `docker-compose.yml` is the single startup and container configuration.
- `observability/` contains the version-controlled Loki, Alloy, Grafana data source,
  and dashboard configuration.
- `Dockerfile` is shared by all four APIs and receives the project path as a build argument.
- `.run/Debug Entire Application.run.xml` is the only shared Rider run configuration.
- Each API's `appsettings.json` contains only its application-level defaults; Compose overrides container addresses, ports, credentials, and database paths through environment variables.

SQLite files and observability data are stored in separate named volumes. The
application volume mounts do not cover `/app`, so they cannot hide the published
application binaries.
