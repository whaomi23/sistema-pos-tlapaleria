namespace Tlapaleria.Application.Contracts;

public sealed record AdjustStockRequest(Guid ProductId, decimal Quantity, decimal? UnitCost, string Reason, string User);

public sealed record ReceivePurchaseRequest(
    Guid ProductId, decimal PurchaseQuantity, decimal PurchaseUnitCost, string Reference, string User);

public sealed record StockMovementDto(
    Guid Id,
    Guid ProductId,
    string Sku,
    string ProductName,
    string Type,
    string DocumentReference,
    decimal Quantity,
    decimal PreviousStock,
    decimal NewStock,
    decimal UnitCost,
    string User,
    DateTimeOffset OccurredAt);
