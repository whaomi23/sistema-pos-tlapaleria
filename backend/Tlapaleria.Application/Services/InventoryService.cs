using FluentValidation;
using Tlapaleria.Application.Abstractions;
using Tlapaleria.Application.Contracts;
using Tlapaleria.Domain.Entities;
using Tlapaleria.Domain.Exceptions;

namespace Tlapaleria.Application.Services;

public sealed class InventoryService(
    IProductRepository products,
    IInventoryRepository inventory,
    IUnitOfWork unitOfWork,
    IValidator<AdjustStockRequest> validator,
    IValidator<ReceivePurchaseRequest> receiptValidator)
{
    public async Task<StockMovementDto> AdjustAsync(AdjustStockRequest request, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);

        var product = await products.GetByIdAsync(request.ProductId, cancellationToken)
            ?? throw new DomainException("No se encontró el producto.", 404);
        var (previous, current) = product.AdjustStock(request.Quantity, request.UnitCost);
        var movement = new StockMovement(
            product.Id, "Ajuste", request.Reason, request.Quantity, previous, current,
            request.UnitCost ?? product.AverageCost, request.User);
        await inventory.AddMovementAsync(movement, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return ToDto(movement, product);
    }

    public async Task<StockMovementDto> ReceivePurchaseAsync(
        ReceivePurchaseRequest request, CancellationToken cancellationToken)
    {
        await receiptValidator.ValidateAndThrowAsync(request, cancellationToken);
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);

        var product = await products.GetByIdAsync(request.ProductId, cancellationToken)
            ?? throw new DomainException("No se encontró el producto.", 404);
        var (previous, current, baseQuantity, baseUnitCost) =
            product.ReceivePurchase(request.PurchaseQuantity, request.PurchaseUnitCost);
        var movement = new StockMovement(
            product.Id, "Entrada compra", request.Reference, baseQuantity, previous, current,
            baseUnitCost, request.User);
        await inventory.AddMovementAsync(movement, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return ToDto(movement, product);
    }

    public async Task<PagedResult<StockMovementDto>> ListAsync(
        Guid? productId, int page, int pageSize, CancellationToken cancellationToken)
    {
        ProductService.ValidatePaging(page, pageSize);
        var result = await inventory.ListMovementsAsync(productId, page, pageSize, cancellationToken);
        var items = result.Items.Select(x => ToDto(x, x.Product)).ToArray();
        return new PagedResult<StockMovementDto>(items, page, pageSize, result.TotalCount);
    }

    private static StockMovementDto ToDto(StockMovement movement, Product product) => new(
        movement.Id, movement.ProductId, product.Sku, product.Name, movement.Type, movement.DocumentReference,
        movement.Quantity, movement.PreviousStock, movement.NewStock, movement.UnitCost, movement.User,
        movement.OccurredAt);
}
