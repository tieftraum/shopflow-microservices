import amqp from "amqplib";
import { orderPlacedExchange, readOrderPlaced } from "./orderPlaced.js";

const retryDelayMs = 5000;

export function createOrderPlacedConsumer({ url, queueName, store, logger = console }) {
  let connection;
  let channel;
  let stopped = false;
  let connected = false;
  let reconnectTimer;

  async function connect() {
    if (stopped) return;

    try {
      connection = await amqp.connect(url);
      connection.on("error", error => logger.error("RabbitMQ connection error", error));
      connection.on("close", () => {
        connected = false;
        if (!stopped) {
          logger.warn(`RabbitMQ disconnected; retrying in ${retryDelayMs / 1000}s`);
          reconnectTimer = setTimeout(connect, retryDelayMs);
        }
      });

      channel = await connection.createChannel();
      await channel.assertExchange(orderPlacedExchange, "fanout", { durable: true });
      await channel.assertQueue(queueName, { durable: true });
      await channel.bindQueue(queueName, orderPlacedExchange, "");
      await channel.prefetch(20);
      await channel.consume(queueName, delivery => {
        if (!delivery) return;

        try {
          const order = readOrderPlaced(delivery.content);
          const inserted = store.recordOrder(order);
          logger.info(
            inserted
              ? `Projected order ${order.orderId}`
              : `Ignored duplicate order ${order.orderId}`
          );
          channel.ack(delivery);
        } catch (error) {
          logger.error("Rejected invalid OrderPlaced event", error);
          channel.nack(delivery, false, false);
        }
      });

      connected = true;
      logger.info(`Listening on RabbitMQ queue "${queueName}"`);
    } catch (error) {
      connected = false;
      logger.error(`RabbitMQ unavailable; retrying in ${retryDelayMs / 1000}s`, error);
      reconnectTimer = setTimeout(connect, retryDelayMs);
    }
  }

  return {
    start: connect,
    isConnected: () => connected,
    async stop() {
      stopped = true;
      clearTimeout(reconnectTimer);
      try {
        await channel?.close();
        await connection?.close();
      } catch {
        // The broker may already have closed the connection.
      }
    }
  };
}
