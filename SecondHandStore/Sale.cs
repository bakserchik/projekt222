namespace SecondHandStore.Models;

public sealed class Sale(int id, DateTime saleDate, Customer customer, string description, decimal total)
{
    public int Id { get; } = id;
    public DateTime SaleDate { get; } = saleDate;
    public Customer Customer { get; } = customer;
    public string Description { get; } = description;
    public decimal Total { get; } = total;
}
