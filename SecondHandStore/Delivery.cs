namespace SecondHandStore.Models;

public sealed class Delivery(int id, Supplier supplier, DateTime deliveryDate, string notes)
{
    public int Id { get; } = id;
    public Supplier Supplier { get; } = supplier;
    public DateTime DeliveryDate { get; } = deliveryDate.Date;
    public string Notes { get; } = notes.Trim();
    public override string ToString() => $"#{Id} · {Supplier.Name} · {DeliveryDate:dd.MM.yyyy}";
}
