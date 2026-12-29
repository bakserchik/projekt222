namespace SecondHandStore.Models;

public sealed class Discount
{
    public DayOfWeek Day { get; }
    public int Percentage { get; }

    public Discount(DayOfWeek day, int percentage)
    {
        if (!Enum.IsDefined(day) || percentage is < 0 or > 100)
            throw new ArgumentException("Wybierz dzień i rabat od 0 do 100%.");
        Day = day;
        Percentage = percentage;
    }

    public decimal Apply(decimal price) =>
        Math.Round(price * (100 - Percentage) / 100m, 2, MidpointRounding.AwayFromZero);
}
