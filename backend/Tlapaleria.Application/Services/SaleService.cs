using FluentValidation;
using Tlapaleria.Application.Abstractions;
using Tlapaleria.Application.Contracts;
using Tlapaleria.Domain.Entities;
using Tlapaleria.Domain.Exceptions;

namespace Tlapaleria.Application.Services;

public sealed class SaleService(
    IProductRepository products,
    ISaleRepository sales,
    IInventoryRepository inventory,
    IUnitOfWork unitOfWork,
    IValidator<CreateSaleRequest> validator)
{
    public async Task<SaleDto> CreateAsync(CreateSaleRequest request, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);

        var quantities = request.Items
            .GroupBy(x => x.ProductId)
            .ToDictionary(group => group.Key, group => group.Sum(x => x.Quantity))
            .OrderBy(pair => pair.Key);
        var lines = new List<(Product Product, decimal Quantity, decimal UnitPrice, SaleLine Line)>();

        foreach (var (productId, quantity) in quantities)
        {
            var product = await products.GetByIdAsync(productId, cancellationToken)
                ?? throw new DomainException("Uno de los productos no existe.", 404);
            if (product.Stock < quantity)
                throw new DomainException($"Existencia insuficiente para {product.Name}.", 409);

            var unitPrice = product.PriceFor(quantity);
            lines.Add((product, quantity, unitPrice,
                new SaleLine(product.Id, product.Name, quantity, unitPrice, product.TaxRate)));
        }

        var subtotal = lines.Sum(x => x.Line.Subtotal);
        var tax = lines.Sum(x => x.Line.Tax);
        var total = subtotal + tax;
        var cashReceived = request.PaymentMethod == "Efectivo" ? request.CashReceived!.Value : 0m;
        if (request.PaymentMethod == "Efectivo" && cashReceived < total)
            throw new DomainException("El efectivo recibido no cubre el total.");

        var sale = new Sale(
            request.PaymentMethod, subtotal, tax, total, cashReceived,
            request.PaymentMethod == "Efectivo" ? cashReceived - total : 0m, request.Cashier);
        foreach (var (_, _, _, line) in lines)
            sale.AddLine(line);

        await sales.AddAsync(sale, cancellationToken);
        foreach (var (product, quantity, _, _) in lines)
        {
            var (previous, current) = product.AdjustStock(-quantity, null);
            await inventory.AddMovementAsync(
                new StockMovement(product.Id, "Venta", sale.Folio, -quantity, previous, current,
                    product.AverageCost, request.Cashier),
                cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return ToDto(sale, cashReceived);
    }

    public async Task<SaleDto> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var sale = await sales.GetByIdAsync(id, cancellationToken)
            ?? throw new DomainException("No se encontró la venta.", 404);
        return ToDto(sale, sale.CashReceived);
    }

    private static SaleDto ToDto(Sale sale, decimal cashReceived) => new(
        sale.Id, sale.Folio, sale.PaymentMethod, sale.Subtotal, sale.Tax, sale.Total, cashReceived, sale.Change,
        sale.Cashier, sale.CreatedAt, sale.Lines.Select(line => new SaleLineDto(
            line.ProductId, line.ProductName, line.Quantity, line.UnitPrice, line.Subtotal, line.Tax, line.Total)).ToArray());
}
