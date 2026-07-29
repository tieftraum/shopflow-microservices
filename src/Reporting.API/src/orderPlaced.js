export const orderPlacedExchange = "Shared.Contracts.Events:OrderPlaced";

function value(source, camelCase, pascalCase) {
    return source?.[camelCase] ?? source?.[pascalCase];
}

export function readOrderPlaced(content) {
    const envelope = JSON.parse(content.toString("utf8"));
    const message = envelope.message ?? envelope.Message ?? envelope;

    const order = {
        orderId: value(message, "orderId", "OrderId"),
        customerName: value(message, "customerName", "CustomerName"),
        productId: value(message, "productId", "ProductId"),
        quantity: Number(value(message, "quantity", "Quantity")),
        totalAmount: Number(value(message, "totalAmount", "TotalAmount")),
        placedAt: value(message, "placedAt", "PlacedAt")
    };

    if (
        !order.orderId ||
        !order.customerName ||
        !order.productId ||
        !Number.isInteger(order.quantity) ||
        order.quantity <= 0 ||
        !Number.isFinite(order.totalAmount) ||
        order.totalAmount < 0 ||
        !order.placedAt
    ) {
        throw new Error("OrderPlaced message is missing required fields");
    }

    return order;
}
