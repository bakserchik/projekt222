namespace SecondHandStore.Models;

public sealed class Supplier
{
    public string Name { get; }
    public string Contact { get; }

    public Supplier(string name, string contact = "")
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Podaj nazwę dostawcy.");
        Name = name.Trim();
        Contact = contact.Trim();
    }
}
