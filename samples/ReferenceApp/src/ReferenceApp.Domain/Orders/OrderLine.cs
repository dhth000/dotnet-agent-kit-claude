using ReferenceApp.Domain.Common;

namespace ReferenceApp.Domain.Orders;

public sealed class OrderLine
{
    internal OrderLine(string sku, int quantity, Money unitPrice)
    {
        if (string.IsNullOrWhiteSpace(sku))
        {
            throw new DomainException("SKU is required.");
        }

        if (quantity <= 0)
        {
            throw new DomainException("Quantity must be positive.");
        }

        Id = Guid.CreateVersion7();
        Sku = sku;
        Quantity = quantity;
        UnitPrice = unitPrice;
    }

    // Required by EF Core materialization.
    private OrderLine()
    {
        Sku = string.Empty;
        UnitPrice = Money.Zero("XXX");
    }

    public Guid Id { get; private set; }

    public string Sku { get; private set; }

    public int Quantity { get; private set; }

    public Money UnitPrice { get; private set; }

    public Money LineTotal => UnitPrice.Multiply(Quantity);
}

public sealed record OrderLineSpec(string Sku, int Quantity, Money UnitPrice);
