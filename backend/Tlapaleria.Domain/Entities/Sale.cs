using Tlapaleria.Domain.Exceptions;

namespace Tlapaleria.Domain.Entities;

public sealed class Sale
{
    private Sale() { }

    public Sale(
        string paymentMethod, decimal subtotal, decimal tax, decimal total, decimal cashReceived, decimal change,
        string cashier)
    {
        if (string.IsNullOrWhiteSpace(cashier))
            throw new DomainException("El cajero es obligatorio.");

        Id = Guid.NewGuid();
        Folio = $"V-{DateTime.UtcNow:yyyyMMdd}-{Id.ToString("N")[..8].ToUpperInvariant()}";
        PaymentMethod = paymentMethod;
        Subtotal = subtotal;
        Tax = tax;
        Total = total;
        CashReceived = cashReceived;
        Change = change;
        Cashier = cashier.Trim();
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public Guid Id { get; private set; }
    public string Folio { get; private set; } = string.Empty;
    public string PaymentMethod { get; private set; } = string.Empty;
    public decimal Subtotal { get; private set; }
    public decimal Tax { get; private set; }
    public decimal Total { get; private set; }
    public decimal CashReceived { get; private set; }
    public decimal Change { get; private set; }
    public string Cashier { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
    public ICollection<SaleLine> Lines { get; private set; } = new List<SaleLine>();

    public void AddLine(SaleLine line) => Lines.Add(line);
}

public sealed class SaleLine
{
    private SaleLine() { }

    public SaleLine(Guid productId, string productName, decimal quantity, decimal unitPrice, decimal taxRate)
    {
        Id = Guid.NewGuid();
        ProductId = productId;
        ProductName = productName;
        Quantity = quantity;
        UnitPrice = unitPrice;
        TaxRate = taxRate;
        Subtotal = decimal.Round(quantity * unitPrice, 2);
        Tax = decimal.Round(Subtotal * taxRate, 2);
        Total = Subtotal + Tax;
    }

    public Guid Id { get; private set; }
    public Guid SaleId { get; private set; }
    public Sale Sale { get; private set; } = null!;
    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; } = string.Empty;
    public decimal Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal TaxRate { get; private set; }
    public decimal Subtotal { get; private set; }
    public decimal Tax { get; private set; }
    public decimal Total { get; private set; }
}
