using Microsoft.EntityFrameworkCore;
using Tlapaleria.Domain.Entities;

namespace Tlapaleria.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<SaleLine> SaleLines => Set<SaleLine>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("Products");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.RowVersion).IsRowVersion();
            entity.HasIndex(x => x.Sku).IsUnique();
            entity.HasIndex(x => x.Barcode).IsUnique().HasFilter("[Barcode] IS NOT NULL");
            entity.HasIndex(x => new { x.IsActive, x.Name });
            entity.Property(x => x.Sku).HasMaxLength(64).IsRequired();
            entity.Property(x => x.Barcode).HasMaxLength(64);
            entity.Property(x => x.SupplierCode).HasMaxLength(64);
            entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Category).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Brand).HasMaxLength(100);
            entity.Property(x => x.Location).HasMaxLength(200);
            entity.Property(x => x.BaseUnit).HasMaxLength(20).IsRequired();
            entity.Property(x => x.PurchaseUnit).HasMaxLength(20).IsRequired();
            entity.Property(x => x.PurchaseConversion).HasPrecision(18, 3);
            entity.Property(x => x.Stock).HasPrecision(18, 3);
            entity.Property(x => x.MinimumStock).HasPrecision(18, 3);
            entity.Property(x => x.MaximumStock).HasPrecision(18, 3);
            entity.Property(x => x.AverageCost).HasPrecision(18, 2);
            entity.Property(x => x.TaxRate).HasPrecision(5, 4);
            entity.Property(x => x.RetailPrice).HasPrecision(18, 2);
            entity.Property(x => x.WholesalePrice).HasPrecision(18, 2);
            entity.Property(x => x.WholesaleThreshold).HasPrecision(18, 3);
        });

        modelBuilder.Entity<StockMovement>(entity =>
        {
            entity.ToTable("StockMovements");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.ProductId, x.OccurredAt });
            entity.Property(x => x.Type).HasMaxLength(30).IsRequired();
            entity.Property(x => x.DocumentReference).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.Property(x => x.PreviousStock).HasPrecision(18, 3);
            entity.Property(x => x.NewStock).HasPrecision(18, 3);
            entity.Property(x => x.UnitCost).HasPrecision(18, 2);
            entity.Property(x => x.User).HasMaxLength(100).IsRequired();
            entity.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Sale>(entity =>
        {
            entity.ToTable("Sales");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.Folio).IsUnique();
            entity.HasIndex(x => x.CreatedAt);
            entity.Property(x => x.Folio).HasMaxLength(32).IsRequired();
            entity.Property(x => x.PaymentMethod).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Subtotal).HasPrecision(18, 2);
            entity.Property(x => x.Tax).HasPrecision(18, 2);
            entity.Property(x => x.Total).HasPrecision(18, 2);
            entity.Property(x => x.CashReceived).HasPrecision(18, 2);
            entity.Property(x => x.Change).HasPrecision(18, 2);
            entity.Property(x => x.Cashier).HasMaxLength(100).IsRequired();
            entity.HasMany(x => x.Lines).WithOne(x => x.Sale).HasForeignKey(x => x.SaleId);
        });

        modelBuilder.Entity<SaleLine>(entity =>
        {
            entity.ToTable("SaleLines");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ProductName).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.Property(x => x.UnitPrice).HasPrecision(18, 2);
            entity.Property(x => x.TaxRate).HasPrecision(5, 4);
            entity.Property(x => x.Subtotal).HasPrecision(18, 2);
            entity.Property(x => x.Tax).HasPrecision(18, 2);
            entity.Property(x => x.Total).HasPrecision(18, 2);
            entity.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
