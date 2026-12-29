namespace SecondHandStore.Models;

public sealed class Clothing : Product
{
    public string Material { get; }
    public string Season { get; }

    public Clothing(string name, string category, string size, string color,
        string condition, decimal price, int quantity, string material, string season,
        int? deliveryId = null)
        : base(name, category, size, color, condition, price, quantity, deliveryId)
    {
        Material = material.Trim();
        Season = season.Trim();
    }

    public override string GetProductType() => "Odzież";
    public override string GetDetails() => string.Join(" / ",
        new[] { Size, Material, Season }.Where(s => s.Length > 0));
}
