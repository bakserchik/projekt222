using Microsoft.Data.Sqlite;

namespace SecondHandStore.Data;

public sealed class Database(string path)
{
    public SqliteConnection Open()
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path, ForeignKeys = true, DefaultTimeout = 5, Pooling = false
        }.ToString());
        connection.Open();
        return connection;
    }

    public void Initialize()
    {
        using var db = Open();
        using var version = db.Sql("PRAGMA user_version");
        long current = (long)version.ExecuteScalar()!;
        if (current == 1) return;
        if (current != 0) throw new InvalidOperationException("Baza wymaga nowszej wersji programu.");

        using var exists = db.Sql("SELECT 1 FROM sqlite_master WHERE type='table' AND name='Products'");
        bool legacy = exists.ExecuteScalar() != null;
        if (legacy)
        {
            string backup = path + ".bak";
            if (File.Exists(backup))
                throw new InvalidOperationException($"Zachowaj istniejącą kopię pod inną nazwą: {backup}");
            using var copy = new SqliteConnection(new SqliteConnectionStringBuilder
                { DataSource = backup, Pooling = false }.ToString());
            copy.Open();
            db.BackupDatabase(copy);
        }

        using var transaction = db.BeginTransaction();
        void Run(string sql)
        {
            using var command = db.Sql(sql, transaction);
            command.ExecuteNonQuery();
        }

        if (legacy) Run("""
            ALTER TABLE SaleItems RENAME TO OldItems;
            ALTER TABLE Sales RENAME TO OldSales;
            ALTER TABLE Products RENAME TO OldProducts;
            """);

        Run("""
            CREATE TABLE IF NOT EXISTS Suppliers(
                Id INTEGER PRIMARY KEY AUTOINCREMENT, Name TEXT NOT NULL, Contact TEXT);
            CREATE TABLE IF NOT EXISTS Deliveries(
                Id INTEGER PRIMARY KEY AUTOINCREMENT, SupplierId INTEGER REFERENCES Suppliers(Id),
                DeliveryDate TEXT NOT NULL, Notes TEXT);
            CREATE TABLE Products(
                Id INTEGER PRIMARY KEY AUTOINCREMENT, Name TEXT NOT NULL CHECK(length(trim(Name))>0),
                Category TEXT NOT NULL, Size TEXT, Color TEXT, Condition TEXT,
                PriceGr INTEGER NOT NULL CHECK(PriceGr>=0), Quantity INTEGER NOT NULL CHECK(Quantity>=0),
                Material TEXT, Season TEXT, Brand TEXT,
                ProductType TEXT NOT NULL CHECK(ProductType IN ('Odzież','Akcesorium')),
                DeliveryId INTEGER REFERENCES Deliveries(Id), Revision INTEGER NOT NULL DEFAULT 0);
            CREATE TABLE WeeklyDiscounts(
                Weekday INTEGER PRIMARY KEY CHECK(Weekday BETWEEN 0 AND 6),
                Percentage INTEGER NOT NULL CHECK(Percentage BETWEEN 0 AND 100));
            CREATE TABLE Sales(
                Id INTEGER PRIMARY KEY AUTOINCREMENT, SaleDate TEXT NOT NULL,
                TotalGr INTEGER NOT NULL CHECK(TotalGr>=0), CustomerName TEXT);
            CREATE TABLE SaleItems(
                Id INTEGER PRIMARY KEY AUTOINCREMENT, SaleId INTEGER NOT NULL REFERENCES Sales(Id),
                ProductId INTEGER NOT NULL REFERENCES Products(Id), ProductName TEXT NOT NULL,
                Quantity INTEGER NOT NULL CHECK(Quantity>0), UnitPriceGr INTEGER NOT NULL CHECK(UnitPriceGr>=0),
                DiscountPercent INTEGER NOT NULL CHECK(DiscountPercent BETWEEN 0 AND 100));
            CREATE INDEX IX_SaleDate ON Sales(SaleDate);
            CREATE INDEX IX_SaleId ON SaleItems(SaleId);
            CREATE INDEX IX_ProductId ON SaleItems(ProductId);
            CREATE INDEX IX_DeliveryId ON Products(DeliveryId);
            """);

        // Oryginalna baza używała REAL i nie miała numeru wersji.
        if (legacy) Run("""
            INSERT INTO Products(Id,Name,Category,Size,Color,Condition,PriceGr,Quantity,Material,Season,ProductType)
            SELECT Id,Name,Category,Size,Color,
                   CASE WHEN Condition='Добрий' THEN 'Dobry' ELSE Condition END,
                   CAST(round(Price*100) AS INTEGER),Quantity,Material,Season,
                   CASE WHEN ProductType IN ('Akcesorium','Accessory','Аксесуар')
                        THEN 'Akcesorium' ELSE 'Odzież' END FROM OldProducts;
            INSERT INTO Sales(Id,SaleDate,TotalGr,CustomerName)
            SELECT Id,SaleDate,CAST(round(Total*100) AS INTEGER),CustomerName FROM OldSales;
            INSERT INTO SaleItems(Id,SaleId,ProductId,ProductName,Quantity,UnitPriceGr,DiscountPercent)
            SELECT i.Id,i.SaleId,i.ProductId,(SELECT Name FROM Products WHERE Id=i.ProductId),
                   i.Quantity,CAST(round(i.UnitPrice*100) AS INTEGER),0 FROM OldItems i;
            DROP TABLE OldItems;
            DROP TABLE OldSales;
            DROP TABLE OldProducts;
            """);
        Run("PRAGMA user_version = 1");
        transaction.Commit();
    }
}

internal static class SqlExtensions
{
    public static SqliteCommand Sql(this SqliteConnection db, string sql, SqliteTransaction? tx = null)
    {
        var command = db.CreateCommand();
        command.Transaction = tx;
        command.CommandText = sql;
        return command;
    }

    public static void Bind(this SqliteCommand command, string key, object? value) =>
        command.Parameters.AddWithValue("$" + key, value ?? DBNull.Value);
}
