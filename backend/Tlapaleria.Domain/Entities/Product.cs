using Tlapaleria.Domain.Exceptions;

namespace Tlapaleria.Domain.Entities;

public sealed class Product
{
    private Product() { }

    public Product(
        string sku,
        string? barcode,
        string? supplierCode,
        string name,
        string category,
        string? brand,
        string? location,
        string baseUnit,
        string purchaseUnit,
        decimal purchaseConversion,
        decimal minimumStock,
        decimal maximumStock,
        decimal taxRate,
        decimal retailPrice,
        decimal wholesalePrice,
        decimal wholesaleThreshold)
    {
        if (string.IsNullOrWhiteSpace(sku) || string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(category))
            throw new DomainException("El SKU, el nombre y la categoría son obligatorios.");
        if (purchaseConversion <= 0 || minimumStock < 0 || maximumStock < minimumStock)
            throw new DomainException("La conversión y los límites de inventario no son válidos.");
        if (taxRate is not (0m or 0.16m) || retailPrice < 0 || wholesalePrice < 0 || wholesaleThreshold < 0)
            throw new DomainException("Los impuestos o precios no son válidos.");

        Sku = sku.Trim();
        Barcode = Clean(barcode);
        SupplierCode = Clean(supplierCode);
        Name = name.Trim();
        Category = category.Trim();
        Brand = Clean(brand);
        Location = Clean(location);
        BaseUnit = Required(baseUnit, nameof(baseUnit));
        PurchaseUnit = Required(purchaseUnit, nameof(purchaseUnit));
        PurchaseConversion = purchaseConversion;
        MinimumStock = minimumStock;
        MaximumStock = maximumStock;
        TaxRate = taxRate;
        RetailPrice = retailPrice;
        WholesalePrice = wholesalePrice;
        WholesaleThreshold = wholesaleThreshold;
        IsActive = true;
    }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public byte[] RowVersion { get; private set; } = [];
    public string Sku { get; private set; } = string.Empty;
    public string? Barcode { get; private set; }
    public string? SupplierCode { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Category { get; private set; } = string.Empty;
    public string? Brand { get; private set; }
    public string? Location { get; private set; }
    public string BaseUnit { get; private set; } = string.Empty;
    public string PurchaseUnit { get; private set; } = string.Empty;
    public decimal PurchaseConversion { get; private set; }
    public decimal Stock { get; private set; }
    public decimal MinimumStock { get; private set; }
    public decimal MaximumStock { get; private set; }
    public decimal AverageCost { get; private set; }
    public decimal TaxRate { get; private set; }
    public decimal RetailPrice { get; private set; }
    public decimal WholesalePrice { get; private set; }
    public decimal WholesaleThreshold { get; private set; }
    public bool IsActive { get; private set; }

    public decimal PriceFor(decimal quantity) =>
        WholesaleThreshold > 0 && quantity >= WholesaleThreshold ? WholesalePrice : RetailPrice;

    public (decimal Previous, decimal Current) AdjustStock(decimal quantity, decimal? unitCost)
    {
        if (quantity == 0)
            throw new DomainException("La cantidad del ajuste no puede ser cero.");
        if (unitCost < 0)
            throw new DomainException("El costo unitario no puede ser negativo.");

        var previous = Stock;
        var current = previous + quantity;
        if (current < 0)
            throw new DomainException("El ajuste dejaría el inventario en negativo.", 409);

        if (quantity > 0 && unitCost.HasValue)
        {
            AverageCost = current == 0
                ? unitCost.Value
                : decimal.Round(((previous * AverageCost) + (quantity * unitCost.Value)) / current, 2);
        }

        Stock = current;
        return (previous, current);
    }

    public (decimal Previous, decimal Current, decimal BaseQuantity, decimal BaseUnitCost) ReceivePurchase(
        decimal purchaseQuantity, decimal purchaseUnitCost)
    {
        if (purchaseQuantity <= 0 || purchaseUnitCost < 0)
            throw new DomainException("La cantidad de compra debe ser positiva y el costo no puede ser negativo.");

        var baseQuantity = decimal.Round(purchaseQuantity * PurchaseConversion, 3, MidpointRounding.AwayFromZero);
        if (baseQuantity <= 0)
            throw new DomainException("La cantidad recibida es menor a la precisión mínima del inventario.");

        var baseUnitCost = decimal.Round(purchaseUnitCost / PurchaseConversion, 2, MidpointRounding.AwayFromZero);
        var (previous, current) = AdjustStock(baseQuantity, baseUnitCost);
        return (previous, current, baseQuantity, baseUnitCost);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static string Required(string value, string field) =>
        string.IsNullOrWhiteSpace(value) ? throw new DomainException($"{field} es obligatorio.") : value.Trim();
}
