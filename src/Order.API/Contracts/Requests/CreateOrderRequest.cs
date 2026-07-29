namespace Order.API.Contracts.Requests;

public record CreateOrderRequest(
    string CustomerName,
    string CustomerEmail,
    string CustomerPhone,
    string ProductId,
    int Quantity,
    decimal TotalAmount);
