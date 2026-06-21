namespace Shared.Contracts;

public record ProductDto(Guid Id, string Name, string Description, decimal Price, int Stock);

public record CreateProductDto(string Name, string Description, decimal Price, int Stock);

public record OrderItemDto(Guid ProductId, string ProductName, int Quantity, decimal UnitPrice);

public record OrderDto(Guid Id, string CustomerEmail, List<OrderItemDto> Items, decimal Total, string Status, DateTime CreatedAt);

public record CreateOrderItemDto(Guid ProductId, int Quantity);

public record CreateOrderDto(string CustomerEmail, List<CreateOrderItemDto> Items);

public record LoginRequestDto(string Email, string Password);

public record TokenResponseDto(string Token, DateTime ExpiresAt);
