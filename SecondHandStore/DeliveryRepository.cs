using System.Globalization;
using SecondHandStore.Models;

namespace SecondHandStore.Data;

public sealed class DeliveryRepository(Database database)
{
    public int Add(Supplier supplier, DateTime deliveryDate, string notes)
    {
        if (deliveryDate.Date > DateTime.Today)
            throw new ArgumentException("Data przyjęcia nie może być późniejsza niż dzisiaj.");
        using var db = database.Open();
        using var tx = db.BeginTransaction();
        using var find = db.Sql("""
            SELECT Id FROM Suppliers WHERE Name=$name AND COALESCE(Contact,'')=$contact LIMIT 1
            """, tx);
        find.Bind("name", supplier.Name);
        find.Bind("contact", supplier.Contact);
        object? supplierId = find.ExecuteScalar();
        if (supplierId is null)
        {
            using var add = db.Sql("INSERT INTO Suppliers(Name,Contact) VALUES($name,$contact) RETURNING Id", tx);
            add.Bind("name", supplier.Name);
            add.Bind("contact", supplier.Contact);
            supplierId = add.ExecuteScalar();
        }
        using var batch = db.Sql("""
            INSERT INTO Deliveries(SupplierId,DeliveryDate,Notes) VALUES($supplier,$date,$notes) RETURNING Id
            """, tx);
        batch.Bind("supplier", supplierId);
        batch.Bind("date", deliveryDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        batch.Bind("notes", notes.Trim());
        int id = Convert.ToInt32(batch.ExecuteScalar());
        tx.Commit();
        return id;
    }

    public List<Delivery> GetAll()
    {
        using var db = database.Open();
        using var cmd = db.Sql("""
            SELECT d.Id,COALESCE(NULLIF(trim(s.Name),''),'Brak dostawcy'),COALESCE(s.Contact,''),
                   d.DeliveryDate,COALESCE(d.Notes,'')
            FROM Deliveries d LEFT JOIN Suppliers s ON s.Id=d.SupplierId
            ORDER BY d.DeliveryDate DESC,d.Id DESC
            """);
        using var r = cmd.ExecuteReader();
        var list = new List<Delivery>();
        while (r.Read())
            list.Add(new Delivery(r.GetInt32(0), new Supplier(r.GetString(1), r.GetString(2)),
                r.GetDateTime(3), r.GetString(4)));
        return list;
    }
}
