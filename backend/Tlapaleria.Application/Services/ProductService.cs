using FluentValidation;
using Tlapaleria.Application.Abstractions;
using Tlapaleria.Application.Contracts;
using Tlapaleria.Domain.Entities;
using Tlapaleria.Domain.Exceptions;

namespace Tlapaleria.Application.Services;

public sealed class ProductService(
    IProductRepository products,
    IUnitOfWork unitOfWork,
    IValidator<CreateProductRequest> validator)
{
    public async Task<PagedResult<ProductDto>> SearchAsync(
        string? search, int page, int pageSize, string sortBy, bool descending, CancellationToken cancellationToken)
    {
        ValidatePaging(page, pageSize);
        var result = await products.SearchAsync(search, page, pageSize, sortBy, descending, cancellationToken);
        return new PagedResult<ProductDto>(result.Items.Select(ToDto).ToArray(), page, pageSize, result.TotalCount);
    }

    public async Task<ProductDto> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        if (await products.ExistsSkuAsync(request.Sku.Trim(), cancellationToken))
            throw new DomainException("Ya existe un producto con ese SKU.", 409);
        if (!string.IsNullOrWhiteSpace(request.Barcode)
            && await products.ExistsBarcodeAsync(request.Barcode.Trim(), cancellationToken))
            throw new DomainException("Ya existe un producto con ese código de barras.", 409);

        var product = new Product(
            request.Sku, request.Barcode, request.SupplierCode, request.Name, request.Category, request.Brand,
            request.Location, request.BaseUnit, request.PurchaseUnit, request.PurchaseConversion, request.MinimumStock,
            request.MaximumStock, request.TaxRate, request.RetailPrice, request.WholesalePrice,
            request.WholesaleThreshold);
        await products.AddAsync(product, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToDto(product);
    }

    public async Task<ProductDto> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var product = await products.GetByIdAsync(id, cancellationToken)
            ?? throw new DomainException("No se encontró el producto.", 404);
        return ToDto(product);
    }

    internal static ProductDto ToDto(Product product) => new(
        product.Id, product.Sku, product.Barcode, product.SupplierCode, product.Name, product.Category, product.Brand,
        product.Location, product.BaseUnit, product.PurchaseUnit, product.PurchaseConversion, product.Stock,
        product.MinimumStock, product.MaximumStock, product.AverageCost, product.TaxRate, product.RetailPrice,
        product.WholesalePrice, product.WholesaleThreshold);

    internal static void ValidatePaging(int page, int pageSize)
    {
        if (page < 1 || pageSize is < 1 or > 100)
            throw new DomainException("La página debe ser positiva y el tamaño debe estar entre 1 y 100.");
    }
}
