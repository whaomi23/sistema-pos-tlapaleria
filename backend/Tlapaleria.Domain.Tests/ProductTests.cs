using Tlapaleria.Domain.Entities;
using Tlapaleria.Domain.Exceptions;

namespace Tlapaleria.Domain.Tests;

public sealed class ProductTests
{
    [Fact]
    public void ReceivingPurchaseConvertsToBaseUnitsAndRecalculatesWeightedAverageCost()
    {
        var product = CreateProduct(purchaseConversion: 100m);

        var firstReceipt = product.ReceivePurchase(1m, 1000m);
        var secondReceipt = product.ReceivePurchase(0.5m, 600m);

        Assert.Equal(100m, firstReceipt.BaseQuantity);
        Assert.Equal(100m, firstReceipt.Current);
        Assert.Equal(50m, secondReceipt.BaseQuantity);
        Assert.Equal(150m, secondReceipt.Current);
        Assert.Equal(8.67m, product.AverageCost);
    }

    [Fact]
    public void UsesWholesalePriceAtConfiguredQuantityThreshold()
    {
        var product = CreateProduct(wholesaleThreshold: 50m);

        Assert.Equal(2m, product.PriceFor(49.999m));
        Assert.Equal(1.5m, product.PriceFor(50m));
    }

    [Fact]
    public void RejectsAnAdjustmentThatWouldCreateNegativeStock()
    {
        var product = CreateProduct();

        Assert.Throws<DomainException>(() => product.AdjustStock(-0.001m, null));
        Assert.Equal(0m, product.Stock);
    }

    private static Product CreateProduct(
        decimal purchaseConversion = 1m,
        decimal wholesaleThreshold = 0m) =>
        new(
            "SKU-TEST", null, null, "Producto de prueba", "Tornillería", null, null, "pieza", "caja",
            purchaseConversion, 0m, 1000m, 0.16m, 2m, 1.5m, wholesaleThreshold);
}
