using FluentValidation;
using Tlapaleria.Application.Contracts;

namespace Tlapaleria.Application.Validators;

public sealed class CreateProductRequestValidator : AbstractValidator<CreateProductRequest>
{
    public CreateProductRequestValidator()
    {
        RuleFor(x => x.Sku).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Barcode).MaximumLength(64);
        RuleFor(x => x.SupplierCode).MaximumLength(64);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Category).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Brand).MaximumLength(100);
        RuleFor(x => x.Location).MaximumLength(200);
        RuleFor(x => x.BaseUnit).NotEmpty().MaximumLength(20);
        RuleFor(x => x.PurchaseUnit).NotEmpty().MaximumLength(20);
        RuleFor(x => x.PurchaseConversion).GreaterThan(0).PrecisionScale(18, 3, false);
        RuleFor(x => x.MinimumStock).GreaterThanOrEqualTo(0).PrecisionScale(18, 3, false);
        RuleFor(x => x.MaximumStock).GreaterThanOrEqualTo(x => x.MinimumStock).PrecisionScale(18, 3, false);
        RuleFor(x => x.TaxRate).Must(x => x is 0m or 0.16m);
        RuleFor(x => x.RetailPrice).GreaterThanOrEqualTo(0).PrecisionScale(18, 2, false);
        RuleFor(x => x.WholesalePrice).GreaterThanOrEqualTo(0).PrecisionScale(18, 2, false);
        RuleFor(x => x.WholesaleThreshold).GreaterThanOrEqualTo(0).PrecisionScale(18, 3, false);
    }
}

public sealed class AdjustStockRequestValidator : AbstractValidator<AdjustStockRequest>
{
    public AdjustStockRequestValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Quantity).NotEqual(0).PrecisionScale(18, 3, false);
        RuleFor(x => x.UnitCost).GreaterThanOrEqualTo(0).PrecisionScale(18, 2, false)
            .When(x => x.UnitCost.HasValue);
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(200);
        RuleFor(x => x.User).NotEmpty().MaximumLength(100);
    }
}

public sealed class ReceivePurchaseRequestValidator : AbstractValidator<ReceivePurchaseRequest>
{
    public ReceivePurchaseRequestValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.PurchaseQuantity).GreaterThan(0).PrecisionScale(18, 3, false);
        RuleFor(x => x.PurchaseUnitCost).GreaterThanOrEqualTo(0).PrecisionScale(18, 2, false);
        RuleFor(x => x.Reference).NotEmpty().MaximumLength(200);
        RuleFor(x => x.User).NotEmpty().MaximumLength(100);
    }
}

public sealed class CreateSaleRequestValidator : AbstractValidator<CreateSaleRequest>
{
    public CreateSaleRequestValidator()
    {
        RuleFor(x => x.PaymentMethod).Must(x => x is "Efectivo" or "Tarjeta" or "Transferencia");
        RuleFor(x => x.Cashier).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Items).NotEmpty().Must(x => x.Count <= 100);
        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(x => x.ProductId).NotEmpty();
            item.RuleFor(x => x.Quantity).GreaterThan(0).PrecisionScale(18, 3, false);
        });
        RuleFor(x => x.CashReceived)
            .GreaterThanOrEqualTo(0).PrecisionScale(18, 2, false)
            .When(x => x.CashReceived.HasValue);
        RuleFor(x => x.CashReceived)
            .NotNull()
            .When(x => x.PaymentMethod == "Efectivo");
    }
}
