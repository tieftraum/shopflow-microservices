import assert from "node:assert/strict";
import test from "node:test";
import { readOrderPlaced } from "../src/orderPlaced.js";

test("reads the camel-cased MassTransit JSON envelope", () => {
  const result = readOrderPlaced(Buffer.from(JSON.stringify({
    message: {
      orderId: "9ff5a39d-16a3-4c0b-9a22-58910f2bbb22",
      customerName: "Ada Lovelace",
      productId: "PROD-001",
      quantity: 2,
      totalAmount: 149.98,
      placedAt: "2026-07-27T10:00:00Z"
    }
  })));

  assert.equal(result.customerName, "Ada Lovelace");
  assert.equal(result.quantity, 2);
});

test("accepts PascalCase contracts too", () => {
  const result = readOrderPlaced(Buffer.from(JSON.stringify({
    Message: {
      OrderId: "9ff5a39d-16a3-4c0b-9a22-58910f2bbb22",
      CustomerName: "Grace Hopper",
      ProductId: "PROD-002",
      Quantity: 1,
      TotalAmount: 99,
      PlacedAt: "2026-07-27T10:00:00Z"
    }
  })));

  assert.equal(result.productId, "PROD-002");
});

test("rejects malformed events", () => {
  assert.throws(
    () => readOrderPlaced(Buffer.from('{"message":{"orderId":"only-an-id"}}')),
    /missing required fields/
  );
});
