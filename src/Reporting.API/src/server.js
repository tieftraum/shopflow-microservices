import { mkdirSync } from "node:fs";
import { dirname } from "node:path";
import { createReportStore } from "./database.js";
import { createHttpServer } from "./httpServer.js";
import { createLogger } from "./logger.js";
import { createOrderPlacedConsumer } from "./rabbitmq.js";

const port = Number.parseInt(process.env.PORT ?? "8080", 10);
const databasePath = process.env.DATABASE_PATH ?? "./data/reports.db";
const rabbitMqUrl = process.env.RABBITMQ_URL ?? "amqp://guest:guest@localhost:5672";
const queueName = process.env.RABBITMQ_QUEUE ?? "reporting-order-placed";
const logger = createLogger();

mkdirSync(dirname(databasePath), { recursive: true });

const store = createReportStore(databasePath);
const consumer = createOrderPlacedConsumer({
  url: rabbitMqUrl,
  queueName,
  store,
  logger
});
const server = createHttpServer({ store, consumer, logger });

await consumer.start();
server.listen(port, "0.0.0.0", () => {
  logger.information("Reporting.API listening on port {Port}", { Port: port });
});

async function shutdown(signal) {
  logger.information("{Signal} received; shutting down", { Signal: signal });
  server.close();
  await consumer.stop();
  store.close();
  process.exit(0);
}

process.on("SIGTERM", () => shutdown("SIGTERM"));
process.on("SIGINT", () => shutdown("SIGINT"));
