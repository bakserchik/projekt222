namespace SecondHandStore.Models;

public sealed class Customer(string? name = null)
{
    public string FullName { get; } = string.IsNullOrWhiteSpace(name) ? "Gość" : name.Trim();
}
