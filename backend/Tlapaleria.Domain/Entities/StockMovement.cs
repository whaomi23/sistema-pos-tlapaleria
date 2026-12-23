using Tlapaleria.Domain.Exceptions;

namespace Tlapaleria.Domain.Entities;

public sealed class StockMovement
{
    private StockMovement() { }

    public StockMovement(
        Guid productId,
        string type,
        string documentReference,
        decimal quantity,
        decimal previousStock,
        decimal newStock,
        decimal unitCost,
        string user)
    {
        if (string.IsNullOrWhiteSpace(documentReference) || string.IsNullOrWhiteSpace(user))
            throw new DomainException("El documento de origen y el usuario son obligatorios.");

        Id = Guid.NewGuid();
        ProductId = productId;
        Type = type;
        DocumentReference = documentReference.Trim();
        Quantity = quantity;
        PreviousStock = previousStock;
        NewStock = newStock;
        UnitCost = unitCost;
        User = user.Trim();
        OccurredAt = DateTimeOffset.UtcNow;
    }

    public Guid Id { get; private set; }
    public Guid ProductId { get; private set; }
    public Product Product { get; private set; } = null!;
    public string Type { get; private set; } = string.Empty;
    public string DocumentReference { get; private set; } = string.Empty;
    public decimal Quantity { get; private set; }
    public decimal PreviousStock { get; private set; }
    public decimal NewStock { get; private set; }
    public decimal UnitCost { get; private set; }
    public string User { get; private set; } = string.Empty;
    public DateTimeOffset OccurredAt { get; private set; }
}
