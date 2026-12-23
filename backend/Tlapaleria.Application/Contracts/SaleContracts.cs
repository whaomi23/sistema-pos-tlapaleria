namespace Tlapaleria.Application.Contracts;

public sealed record CreateSaleRequest(
    string PaymentMethod,
    decimal? CashReceived,
    string Cashier,
    IReadOnlyList<SaleItemRequest> Items);

public sealed record SaleItemRequest(Guid ProductId, decimal Quantity);

public sealed record SaleLineDto(
    Guid ProductId,
    string ProductName,
    decimal Quantity,
    decimal UnitPrice,
    decimal Subtotal,
    decimal Tax,
    decimal Total);

public sealed record SaleDto(
    Guid Id,
    string Folio,
    string PaymentMethod,
    decimal Subtotal,
    decimal Tax,
    decimal Total,
    decimal CashReceived,
    decimal Change,
    string Cashier,
    DateTimeOffset CreatedAt,
    IReadOnlyList<SaleLineDto> Items);
