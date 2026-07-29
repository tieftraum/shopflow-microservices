namespace Order.API.Contracts.Responses;

public record OrderResponse(
    Guid OrderId,
    string CustomerName,
    string CustomerEmail,
    string CustomerPhone,
    string ProductId,
    int Quantity,
    decimal TotalAmount,
    string Status,
    DateTime PlacedAt);
