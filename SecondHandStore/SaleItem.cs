namespace SecondHandStore.Models;

public sealed class SaleItem(Product product, int quantity, decimal unitPrice, int discount)
{
    public Product Product { get; } = product;
    public int Quantity { get; } = quantity > 0 && quantity <= product.Quantity
        ? quantity : throw new InvalidOperationException("Nieprawidłowa liczba sztuk lub brak towaru.");
    public decimal UnitPrice { get; } = unitPrice;
    public int Discount { get; } = discount;
    public decimal Total => UnitPrice * Quantity;
}
