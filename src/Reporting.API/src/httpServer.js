import http from "node:http";

function sendJson(response, statusCode, body) {
  response.writeHead(statusCode, {
    "content-type": "application/json; charset=utf-8",
    "cache-control": "no-store"
  });
  response.end(JSON.stringify(body));
}

export function createHttpServer({ store, consumer, logger, serviceName = "Reporting.API" }) {
  return http.createServer((request, response) => {
    const startedAt = process.hrtime.bigint();
    const url = new URL(request.url, "http://localhost");

    response.once("finish", () => {
      const elapsedMilliseconds = Number(process.hrtime.bigint() - startedAt) / 1e6;
      logger?.information(
        "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {ElapsedMilliseconds} ms",
        {
          RequestMethod: request.method,
          RequestPath: url.pathname,
          StatusCode: response.statusCode,
          ElapsedMilliseconds: elapsedMilliseconds
        }
      );
    });

    if (request.method !== "GET") {
      sendJson(response, 405, { error: "Method not allowed" });
      return;
    }

    if (url.pathname === "/reports/summary") {
      sendJson(response, 200, store.summary());
      return;
    }

    if (url.pathname === "/reports/products") {
      sendJson(response, 200, store.products());
      return;
    }

    if (url.pathname === "/reports/recent-orders") {
      const requested = Number.parseInt(url.searchParams.get("limit") ?? "20", 10);
      const limit = Number.isFinite(requested) ? Math.min(Math.max(requested, 1), 100) : 20;
      sendJson(response, 200, store.recentOrders(limit));
      return;
    }

    if (url.pathname === "/healthz") {
      const startedAt = process.hrtime.bigint();
      const databaseHealthy = store.check();
      const rabbitHealthy = consumer.isConnected();
      const elapsedSeconds = Number(process.hrtime.bigint() - startedAt) / 1e9;
      const healthy = databaseHealthy && rabbitHealthy;

      sendJson(response, healthy ? 200 : 503, {
        status: healthy ? "Healthy" : "Unhealthy",
        totalDuration: `00:00:${elapsedSeconds.toFixed(7)}`,
        entries: {
          "reports-database": {
            status: databaseHealthy ? "Healthy" : "Unhealthy",
            duration: `00:00:${elapsedSeconds.toFixed(7)}`,
            data: {}
          },
          rabbitmq: {
            status: rabbitHealthy ? "Healthy" : "Unhealthy",
            duration: "00:00:00.0000000",
            data: {}
          }
        }
      });
      return;
    }

    if (url.pathname === "/health") {
      sendJson(response, 200, {
        service: serviceName,
        status: "healthy",
        rabbitMqConnected: consumer.isConnected(),
        time: new Date().toISOString()
      });
      return;
    }

    sendJson(response, 404, { error: "Route not found" });
  });
}
