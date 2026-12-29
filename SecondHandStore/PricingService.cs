using SecondHandStore.Models;

namespace SecondHandStore.Services;

public static class PricingService
{
    public static decimal Calculate(Product product, Discount discount) =>
        discount.Apply(product.Price);

    // W bazie zapisujemy liczby całkowite. Nie zaokrąglamy po cichu danych z formularza.
    public static long ToGrosze(decimal amount)
    {
        if (amount < 0 || decimal.Round(amount, 2) != amount)
            throw new ArgumentException("Nieprawidłowa kwota.");
        return checked((long)(amount * 100m));
    }

    public static decimal FromGrosze(long value) => value / 100m;
}
