import assert from "node:assert/strict";
import test from "node:test";
import { createReportStore } from "../src/database.js";

test("builds an idempotent reporting projection", () => {
  const store = createReportStore(":memory:");
  const order = {
    orderId: "9ff5a39d-16a3-4c0b-9a22-58910f2bbb22",
    customerName: "Ada Lovelace",
    productId: "PROD-001",
    quantity: 2,
    totalAmount: 149.98,
    placedAt: "2026-07-27T10:00:00Z"
  };

  assert.equal(store.recordOrder(order), true);
  assert.equal(store.recordOrder(order), false);
  assert.deepEqual(store.summary(), {
    totalOrders: 1,
    totalUnits: 2,
    totalRevenue: 149.98,
    averageOrderValue: 149.98,
    uniqueProducts: 1,
    lastOrderAt: "2026-07-27T10:00:00Z"
  });
  assert.equal(store.products()[0].productId, "PROD-001");

  store.close();
});
