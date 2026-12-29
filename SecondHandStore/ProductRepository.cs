using Microsoft.Data.Sqlite;
using SecondHandStore.Models;
using SecondHandStore.Services;

namespace SecondHandStore.Data;

public sealed class ProductRepository(Database database)
{
    private const string Select = """
        SELECT Id,Name,Category,Size,Color,Condition,PriceGr,Quantity,Material,Season,Brand,
               ProductType,DeliveryId,Revision FROM Products
        """;

    public List<Product> GetAll(string search = "", int? deliveryId = null, bool available = false)
    {
        using var db = database.Open();
        using var cmd = db.Sql(Select + """

             WHERE ($delivery IS NULL OR DeliveryId=$delivery)
               AND ($available=0 OR Quantity>0) ORDER BY Name,Id
            """);
        cmd.Bind("delivery", deliveryId);
        cmd.Bind("available", available);
        using var reader = cmd.ExecuteReader();
        var result = new List<Product>();
        string term = search.Trim();
        while (reader.Read())
        {
            var p = Read(reader);
            // Wbudowane LIKE w SQLite pomija wielkość liter tylko w alfabecie ASCII.
            if (p.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                p.Category.Contains(term, StringComparison.OrdinalIgnoreCase))
                result.Add(p);
        }
        return result;
    }

    internal static Product Find(SqliteConnection db, SqliteTransaction tx, int id)
    {
        using var cmd = db.Sql(Select + " WHERE Id=$id", tx);
        cmd.Bind("id", id);
        using var reader = cmd.ExecuteReader();
        if (!reader.Read()) throw new InvalidOperationException("Nie znaleziono towaru.");
        return Read(reader);
    }

    private static Product Read(SqliteDataReader r)
    {
        string Text(int i) => r.IsDBNull(i) ? "" : r.GetString(i);
        int? batch = r.IsDBNull(12) ? null : r.GetInt32(12);
        decimal price = PricingService.FromGrosze(r.GetInt64(6));
        int stock = r.GetInt32(7);
        Product product = Text(11) switch
        {
            "Odzież" => new Clothing(Text(1), Text(2), Text(3), Text(4), Text(5),
                price, stock, Text(8), Text(9), batch),
            "Akcesorium" => new Accessory(Text(1), Text(2), Text(4), price, stock,
                Text(10), Text(5), batch),
            _ => throw new InvalidDataException("Nieznany typ towaru.")
        };
        product.Id = r.GetInt32(0);
        product.Revision = r.GetInt64(13);
        return product;
    }

    public int Add(Product product)
    {
        using var db = database.Open();
        using var cmd = db.Sql("""
            INSERT INTO Products(Name,Category,Size,Color,Condition,PriceGr,Quantity,Material,
                                 Season,Brand,ProductType,DeliveryId)
            VALUES($name,$category,$size,$color,$state,$price,$qty,$material,
                   $season,$brand,$type,$delivery) RETURNING Id
            """);
        BindProduct(cmd, product);
        product.Id = Convert.ToInt32(cmd.ExecuteScalar());
        product.Revision = 0;
        return product.Id;
    }

    public void Update(Product original, Product edited)
    {
        using var db = database.Open();
        using var cmd = db.Sql("""
            UPDATE Products SET Name=$name, Category=$category, Size=$size, Color=$color,
                Condition=$state, PriceGr=$price, Quantity=$qty, Material=$material,
                Season=$season, Brand=$brand, ProductType=$type, DeliveryId=$delivery,
                Revision=Revision+1
            WHERE Id=$id AND Revision=$revision
            """);
        BindProduct(cmd, edited);
        CheckChange(cmd, original);
        edited.Id = original.Id;
        edited.Revision = original.Revision + 1;
    }

    public void Delete(Product product)
    {
        using var db = database.Open();
        using var cmd = db.Sql("DELETE FROM Products WHERE Id=$id AND Revision=$revision");
        try { CheckChange(cmd, product); }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
        {
            throw new InvalidOperationException("Towar występuje w historii sprzedaży. Nie można go usunąć.", ex);
        }
    }

    private static void CheckChange(SqliteCommand cmd, Product product)
    {
        cmd.Bind("id", product.Id);
        cmd.Bind("revision", product.Revision);
        if (cmd.ExecuteNonQuery() != 1)
            throw new InvalidOperationException("Towar zmienił się lub został usunięty. Odśwież listę.");
    }

    private static void BindProduct(SqliteCommand cmd, Product p)
    {
        cmd.Bind("name", p.Name); cmd.Bind("category", p.Category);
        cmd.Bind("size", p.Size); cmd.Bind("color", p.Color);
        cmd.Bind("state", p.Condition); cmd.Bind("price", PricingService.ToGrosze(p.Price));
        cmd.Bind("qty", p.Quantity); cmd.Bind("delivery", p.DeliveryId);
        cmd.Bind("material", (p as Clothing)?.Material); cmd.Bind("season", (p as Clothing)?.Season);
        cmd.Bind("brand", (p as Accessory)?.Brand); cmd.Bind("type", p.GetProductType());
    }
}
