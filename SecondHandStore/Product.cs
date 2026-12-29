namespace SecondHandStore.Models;

public abstract class Product
{
    public int Id { get; internal set; }
    public int? DeliveryId { get; }
    public string Name { get; }
    public string Category { get; }
    public string Size { get; }
    public string Color { get; }
    public string Condition { get; }
    public decimal Price { get; }
    public int Quantity { get; }
    public long Revision { get; internal set; }

    protected Product(string name, string category, string size, string color,
        string condition, decimal price, int quantity, int? deliveryId)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Podaj nazwę towaru.");
        if (price < 0 || price != decimal.Round(price, 2))
            throw new ArgumentException("Cena musi być nieujemna i podana z dokładnością do grosza.");
        if (quantity < 0)
            throw new ArgumentException("Stan magazynowy nie może być ujemny.");

        Name = name.Trim();
        Category = category.Trim();
        Size = size.Trim();
        Color = color.Trim();
        Condition = string.IsNullOrWhiteSpace(condition) ? "Dobry" : condition.Trim();
        Price = price;
        Quantity = quantity;
        DeliveryId = deliveryId;
    }

    public abstract string GetProductType();
    public abstract string GetDetails();
    public override string ToString() => $"{Name} · {GetProductType()} · {Price:N2} zł";
}
