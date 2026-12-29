namespace SecondHandStore.Models;

public sealed class Accessory : Product
{
    public string Brand { get; }

    public Accessory(string name, string category, string color, decimal price,
        int quantity, string brand, string condition = "Dobry", int? deliveryId = null)
        : base(name, category, "-", color, condition, price, quantity, deliveryId)
    {
        Brand = brand.Trim();
    }

    public override string GetProductType() => "Akcesorium";
    public override string GetDetails() => Brand;
}
