using Microsoft.EntityFrameworkCore;
using Tlapaleria.Application.Abstractions;
using Tlapaleria.Domain.Entities;

namespace Tlapaleria.Infrastructure.Persistence;

public sealed class ProductRepository(AppDbContext dbContext) : IProductRepository
{
    public Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Products.SingleOrDefaultAsync(x => x.Id == id && x.IsActive, cancellationToken);

    public Task<bool> ExistsSkuAsync(string sku, CancellationToken cancellationToken) =>
        dbContext.Products.AnyAsync(x => x.Sku == sku, cancellationToken);

    public Task<bool> ExistsBarcodeAsync(string barcode, CancellationToken cancellationToken) =>
        dbContext.Products.AnyAsync(x => x.Barcode == barcode, cancellationToken);

    public Task AddAsync(Product product, CancellationToken cancellationToken) =>
        dbContext.Products.AddAsync(product, cancellationToken).AsTask();

    public async Task<(IReadOnlyList<Product> Items, int TotalCount)> SearchAsync(
        string? search, int page, int pageSize, string sortBy, bool descending, CancellationToken cancellationToken)
    {
        var query = dbContext.Products.AsNoTracking().Where(x => x.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x =>
                x.Sku.Contains(term)
                || (x.Barcode != null && x.Barcode.Contains(term))
                || (x.SupplierCode != null && x.SupplierCode.Contains(term))
                || x.Name.Contains(term)
                || (x.Brand != null && x.Brand.Contains(term))
                || (x.Location != null && x.Location.Contains(term)));
        }

        var total = await query.CountAsync(cancellationToken);
        query = (sortBy.ToLowerInvariant(), descending) switch
        {
            ("sku", false) => query.OrderBy(x => x.Sku),
            ("sku", true) => query.OrderByDescending(x => x.Sku),
            ("stock", false) => query.OrderBy(x => x.Stock),
            ("stock", true) => query.OrderByDescending(x => x.Stock),
            ("price", false) => query.OrderBy(x => x.RetailPrice),
            ("price", true) => query.OrderByDescending(x => x.RetailPrice),
            ("name", true) => query.OrderByDescending(x => x.Name),
            _ => query.OrderBy(x => x.Name)
        };

        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return (items, total);
    }
}

public sealed class InventoryRepository(AppDbContext dbContext) : IInventoryRepository
{
    public Task AddMovementAsync(StockMovement movement, CancellationToken cancellationToken) =>
        dbContext.StockMovements.AddAsync(movement, cancellationToken).AsTask();

    public async Task<(IReadOnlyList<StockMovement> Items, int TotalCount)> ListMovementsAsync(
        Guid? productId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = dbContext.StockMovements.AsNoTracking().Include(x => x.Product).AsQueryable();
        if (productId.HasValue)
            query = query.Where(x => x.ProductId == productId.Value);

        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(x => x.OccurredAt)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return (items, total);
    }
}

public sealed class SaleRepository(AppDbContext dbContext) : ISaleRepository
{
    public Task AddAsync(Sale sale, CancellationToken cancellationToken) =>
        dbContext.Sales.AddAsync(sale, cancellationToken).AsTask();

    public Task<Sale?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Sales.AsNoTracking().Include(x => x.Lines)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
}

public sealed class UnitOfWork(AppDbContext dbContext) : IUnitOfWork
{
    public async Task<IApplicationTransaction> BeginTransactionAsync(CancellationToken cancellationToken) =>
        new ApplicationTransaction(await dbContext.Database.BeginTransactionAsync(cancellationToken), dbContext);

    private sealed class ApplicationTransaction(
        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction,
        AppDbContext dbContext) : IApplicationTransaction
    {
        public async Task CommitAsync(CancellationToken cancellationToken)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }
}
