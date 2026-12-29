using System.Globalization;
using SecondHandStore.Models;
using SecondHandStore.Services;

namespace SecondHandStore.Data;

public sealed class SalesRepository(Database database, TimeProvider? clock = null)
{
    private readonly TimeProvider time = clock ?? TimeProvider.System;
    private static string DateKey(DateTime date) =>
        date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public SaleItem Sell(Product selected, int quantity, Discount shown, Customer customer)
    {
        using var db = database.Open();
        using var tx = db.BeginTransaction();
        DateTime now = time.GetLocalNow().DateTime;
        Product product = ProductRepository.Find(db, tx, selected.Id);
        var discount = DiscountRepository.Read(db, now.DayOfWeek, tx);
        if (selected.Revision != product.Revision || shown.Day != discount.Day ||
            shown.Percentage != discount.Percentage)
            throw new InvalidOperationException("Towar lub rabat uległ zmianie. Odśwież dane i potwierdź nową cenę.");

        var item = new SaleItem(product, quantity, PricingService.Calculate(product, discount),
            discount.Percentage);
        using var stock = db.Sql("""
            UPDATE Products SET Quantity=Quantity-$qty,Revision=Revision+1
            WHERE Id=$id AND Quantity>=$qty AND Revision=$rev
            """, tx);
        stock.Bind("qty", quantity);
        stock.Bind("id", product.Id);
        stock.Bind("rev", product.Revision);
        if (stock.ExecuteNonQuery() != 1) throw new InvalidOperationException("Brak wystarczającej liczby sztuk.");

        using var sale = db.Sql("""
            INSERT INTO Sales(SaleDate,TotalGr,CustomerName) VALUES($date,$total,$customer) RETURNING Id
            """, tx);
        sale.Bind("date", now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
        sale.Bind("total", PricingService.ToGrosze(item.Total));
        sale.Bind("customer", customer.FullName);
        long id = (long)sale.ExecuteScalar()!;

        using var line = db.Sql("""
            INSERT INTO SaleItems(SaleId,ProductId,ProductName,Quantity,UnitPriceGr,DiscountPercent)
            VALUES($sale,$product,$name,$qty,$price,$discount)
            """, tx);
        line.Bind("sale", id);
        line.Bind("product", product.Id);
        line.Bind("name", product.Name);
        line.Bind("qty", quantity);
        line.Bind("price", PricingService.ToGrosze(item.UnitPrice));
        line.Bind("discount", item.Discount);
        line.ExecuteNonQuery();
        tx.Commit();
        return item;
    }

    public List<Sale> GetSales(DateTime from, DateTime to)
    {
        if (from.Date > to.Date) throw new ArgumentException("Data początkowa jest późniejsza od końcowej.");
        using var db = database.Open();
        using var cmd = db.Sql("""
            SELECT s.Id,s.SaleDate,COALESCE(s.CustomerName,'Gość'),s.TotalGr,
                COALESCE(group_concat(i.ProductName || ' × ' || i.Quantity ||
                    '  (' || i.DiscountPercent || '%)', ', '),'Brak pozycji')
            FROM Sales s LEFT JOIN SaleItems i ON s.Id=i.SaleId
            WHERE s.SaleDate >= $from AND s.SaleDate < $after
            GROUP BY s.Id ORDER BY s.SaleDate DESC,s.Id DESC
            """);
        cmd.Bind("from", DateKey(from));
        cmd.Bind("after", DateKey(to.Date.AddDays(1)));
        using var r = cmd.ExecuteReader();
        var result = new List<Sale>();
        while (r.Read())
            result.Add(new Sale(r.GetInt32(0), r.GetDateTime(1), new Customer(r.GetString(2)),
                r.GetString(4), PricingService.FromGrosze(r.GetInt64(3))));
        return result;
    }

    public decimal GetRevenue(DateTime from, DateTime to) => GetSales(from, to).Sum(s => s.Total);
}
