using Microsoft.Data.Sqlite;
using SecondHandStore.Models;

namespace SecondHandStore.Data;

public sealed class DiscountRepository(Database database)
{
    public void Save(Discount discount)
    {
        using var db = database.Open();
        using var cmd = db.Sql("""
            INSERT INTO WeeklyDiscounts(Weekday,Percentage) VALUES($day,$pct)
            ON CONFLICT(Weekday) DO UPDATE SET Percentage=excluded.Percentage
            """);
        cmd.Bind("day", (int)discount.Day);
        cmd.Bind("pct", discount.Percentage);
        cmd.ExecuteNonQuery();
    }

    public Discount Get(DayOfWeek day)
    {
        using var db = database.Open();
        return Read(db, day);
    }

    internal static Discount Read(SqliteConnection db, DayOfWeek day, SqliteTransaction? tx = null)
    {
        using var cmd = db.Sql("SELECT Percentage FROM WeeklyDiscounts WHERE Weekday=$day", tx);
        cmd.Bind("day", (int)day);
        return new Discount(day, Convert.ToInt32(cmd.ExecuteScalar() ?? 0));
    }

    public List<Discount> GetWeek()
    {
        using var db = database.Open();
        return Enumerable.Range(1, 7).Select(i => Read(db, (DayOfWeek)(i % 7))).ToList();
    }
}
