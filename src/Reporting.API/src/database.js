import Database from "better-sqlite3";

export function createReportStore(filename) {
  const db = new Database(filename);
  db.pragma("journal_mode = WAL");
  db.pragma("foreign_keys = ON");

  db.exec(`
    CREATE TABLE IF NOT EXISTS order_facts (
      order_id TEXT PRIMARY KEY,
      customer_name TEXT NOT NULL,
      product_id TEXT NOT NULL,
      quantity INTEGER NOT NULL CHECK (quantity > 0),
      total_amount REAL NOT NULL CHECK (total_amount >= 0),
      placed_at TEXT NOT NULL,
      recorded_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
    );
    CREATE INDEX IF NOT EXISTS ix_order_facts_product
      ON order_facts(product_id);
    CREATE INDEX IF NOT EXISTS ix_order_facts_placed_at
      ON order_facts(placed_at DESC);
  `);

  const insertOrder = db.prepare(`
    INSERT INTO order_facts (
      order_id, customer_name, product_id, quantity, total_amount, placed_at
    ) VALUES (
      @orderId, @customerName, @productId, @quantity, @totalAmount, @placedAt
    )
    ON CONFLICT(order_id) DO NOTHING
  `);

  const getSummary = db.prepare(`
    SELECT
      COUNT(*) AS totalOrders,
      COALESCE(SUM(quantity), 0) AS totalUnits,
      COALESCE(ROUND(SUM(total_amount), 2), 0) AS totalRevenue,
      COALESCE(ROUND(AVG(total_amount), 2), 0) AS averageOrderValue,
      COUNT(DISTINCT product_id) AS uniqueProducts,
      MAX(placed_at) AS lastOrderAt
    FROM order_facts
  `);

  const getProducts = db.prepare(`
    SELECT
      product_id AS productId,
      COUNT(*) AS orderCount,
      SUM(quantity) AS unitsSold,
      ROUND(SUM(total_amount), 2) AS revenue
    FROM order_facts
    GROUP BY product_id
    ORDER BY revenue DESC, product_id
  `);

  const getRecentOrders = db.prepare(`
    SELECT
      order_id AS orderId,
      customer_name AS customerName,
      product_id AS productId,
      quantity,
      total_amount AS totalAmount,
      placed_at AS placedAt
    FROM order_facts
    ORDER BY placed_at DESC
    LIMIT ?
  `);

  return {
    recordOrder(order) {
      return insertOrder.run(order).changes === 1;
    },
    summary() {
      return getSummary.get();
    },
    products() {
      return getProducts.all();
    },
    recentOrders(limit = 20) {
      return getRecentOrders.all(limit);
    },
    check() {
      return db.prepare("SELECT 1 AS value").get().value === 1;
    },
    close() {
      db.close();
    }
  };
}
