using Tlapaleria.Domain.Entities;

namespace Tlapaleria.Application.Abstractions;

public interface IProductRepository
{
    Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> ExistsSkuAsync(string sku, CancellationToken cancellationToken);
    Task<bool> ExistsBarcodeAsync(string barcode, CancellationToken cancellationToken);
    Task AddAsync(Product product, CancellationToken cancellationToken);
    Task<(IReadOnlyList<Product> Items, int TotalCount)> SearchAsync(
        string? search, int page, int pageSize, string sortBy, bool descending, CancellationToken cancellationToken);
}

public interface IInventoryRepository
{
    Task AddMovementAsync(StockMovement movement, CancellationToken cancellationToken);
    Task<(IReadOnlyList<StockMovement> Items, int TotalCount)> ListMovementsAsync(
        Guid? productId, int page, int pageSize, CancellationToken cancellationToken);
}

public interface ISaleRepository
{
    Task AddAsync(Sale sale, CancellationToken cancellationToken);
    Task<Sale?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}

public interface IApplicationTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken);
}

public interface IUnitOfWork
{
    Task<IApplicationTransaction> BeginTransactionAsync(CancellationToken cancellationToken);
}
