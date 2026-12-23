namespace Tlapaleria.Application.Contracts;

public sealed record CreateProductRequest(
    string Sku,
    string? Barcode,
    string? SupplierCode,
    string Name,
    string Category,
    string? Brand,
    string? Location,
    string BaseUnit,
    string PurchaseUnit,
    decimal PurchaseConversion,
    decimal MinimumStock,
    decimal MaximumStock,
    decimal TaxRate,
    decimal RetailPrice,
    decimal WholesalePrice,
    decimal WholesaleThreshold);

public sealed record ProductDto(
    Guid Id,
    string Sku,
    string? Barcode,
    string? SupplierCode,
    string Name,
    string Category,
    string? Brand,
    string? Location,
    string BaseUnit,
    string PurchaseUnit,
    decimal PurchaseConversion,
    decimal Stock,
    decimal MinimumStock,
    decimal MaximumStock,
    decimal AverageCost,
    decimal TaxRate,
    decimal RetailPrice,
    decimal WholesalePrice,
    decimal WholesaleThreshold);

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
