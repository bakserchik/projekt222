using Microsoft.Data.Sqlite;
using SecondHandStore.Data;
using SecondHandStore.Models;
using SecondHandStore.Services;

var folder = Directory.CreateTempSubdirectory("SecondHandStore-");
int passed = 0;
try
{
    var path = Path.Combine(folder.FullName, "tests.db");
    var db = new Database(path);
    db.Initialize();
    db.Initialize();
    var batches = new DeliveryRepository(db);
    var products = new ProductRepository(db);
    var discounts = new DiscountRepository(db);
    var clock = new TestClock();
    var today = clock.GetLocalNow().Date;
    var sales = new SalesRepository(db, clock);
    var guest = new Customer();
    Product Load(int id) => products.GetAll().Single(p => p.Id == id);
    Discount Rate() => discounts.Get(today.DayOfWeek);
    void Sql(string sql)
    {
        using var connection = db.Open();
        using var cmd = connection.Sql(sql);
        cmd.ExecuteNonQuery();
    }

    Check("Pusta baza i ponowna inicjalizacja", products.GetAll().Count == 0 &&
        discounts.GetWeek().Count == 7 && sales.GetRevenue(today, today) == 0m);
    Throws<ArgumentException>("Pusta nazwa", () => new Accessory(" ", "", "", 1m, 1, ""));
    Throws<ArgumentException>("Cena ujemna", () => new Accessory("A", "", "", -1m, 1, ""));
    Throws<ArgumentException>("Ułamki grosza", () => new Accessory("A", "", "", 1.009m, 1, ""));
    Throws<ArgumentException>("Rabat spoza zakresu", () => new Discount(today.DayOfWeek, 101));
    Throws<ArgumentException>("Przyszła dostawa", () =>
        batches.Add(new Supplier("Hurtownia"), DateTime.Today.AddDays(1), ""));
    int batch = batches.Add(new Supplier("Łódź", "Skład 1"), today, "Partia zimowa");
    Check("Zapis partii i dostawcy", batches.GetAll().Single().Supplier.Name == "Łódź");
    int a = products.Add(new Clothing("Kurtka A", "Odzież", "M", "Granat", "Dobry",
        80m, 1, "Wełna", "Zima", batch));
    int b = products.Add(new Clothing("Kurtka B", "Odzież", "L", "Beż", "Dobry",
        40m, 1, "Len", "Lato", batch));
    Check("Odczyt po otwarciu nowego połączenia",
        new ProductRepository(new Database(path)).GetAll("ODZIEŻ", batch).Count == 2);
    int extra = products.Add(new Accessory("Pasek O'Brien", "Dodatki", "Brąz", 25.05m, 2, "ABC"));
    Check("Polimorfizm i filtr partii", products.GetAll("O'Brien").Single() is Accessory { Brand: "ABC" }
        && products.GetAll("", batch).Count == 2 && Load(a).GetDetails().Contains("Wełna"));
    products.Update(Load(extra), new Accessory("Pasek", "Dodatki", "Brąz", 30m, 3, "DEF"));
    Check("Edycja akcesorium", Load(extra) is Accessory { Price: 30m, Quantity: 3, Brand: "DEF" });
    products.Delete(Load(extra));
    Check("Usunięcie towaru", products.GetAll().Count == 2);
    Check("Domyślna stawka zerowa", PricingService.Calculate(Load(a), Rate()) == 80m);
    discounts.Save(new Discount(today.DayOfWeek, 25));
    Check("Rabat zależny od dnia", discounts.Get(today.AddDays(1).DayOfWeek).Percentage == 0 &&
        PricingService.Calculate(Load(a), Rate()) == 60m);
    Check("Zaokrąglenie połowy grosza", new Discount(today.DayOfWeek, 50).Apply(0.05m) == 0.03m);
    Throws<InvalidOperationException>("Sprzedaż ponad stan", () => sales.Sell(Load(a), 2, Rate(), guest));
    Throws<InvalidOperationException>("Zerowa liczba sztuk", () => sales.Sell(Load(a), 0, Rate(), guest));
    Sql("CREATE TRIGGER TestFailure BEFORE INSERT ON SaleItems BEGIN SELECT RAISE(ABORT,'test'); END;");
    Throws<SqliteException>("Wymuszona awaria zapisu pozycji", () => sales.Sell(Load(a), 1, Rate(), guest));
    Sql("DROP TRIGGER TestFailure");
    Check("Wycofanie całej transakcji", Load(a).Quantity == 1 && sales.GetSales(today, today).Count == 0);
    var old = Load(a);
    Check("Sprzedaż A", sales.Sell(old, 1, Rate(), guest).Total == 60m && Load(a).Quantity == 0);
    Throws<InvalidOperationException>("Ponowna sprzedaż", () => sales.Sell(Load(a), 1, Rate(), guest));
    Throws<InvalidOperationException>("Edycja nieaktualnego stanu", () => products.Update(old, old));
    Throws<InvalidOperationException>("Ochrona historii", () => products.Delete(Load(a)));
    var quote = Rate();
    discounts.Save(new Discount(today.DayOfWeek, 10));
    Throws<InvalidOperationException>("Zmiana stawki w trakcie sprzedaży",
        () => sales.Sell(Load(b), 1, quote, guest));
    discounts.Save(quote);
    Check("Sprzedaż B i utarg", sales.Sell(Load(b), 1, Rate(), guest).Total == 30m &&
        sales.GetRevenue(today, today) == 90m && products.GetAll(available:true).Count == 0);
    discounts.Save(new Discount(today.DayOfWeek, 0));
    products.Update(Load(a), new Clothing("Nowa nazwa", "Odzież", "M", "", "", 200m, 0, "Wełna", "Zima", batch));
    var again = new SalesRepository(new Database(path));
    Check("Historyczna kwota i nazwa po edycji", again.GetRevenue(today, today) == 90m &&
        again.GetSales(today, today).Any(s => s.Description.Contains("Kurtka A")));
    Check("Pusty dzień", again.GetRevenue(today.AddDays(1), today.AddDays(1)) == 0m);
    Throws<ArgumentException>("Odwrócony zakres", () => again.GetSales(today, today.AddDays(-1)));
    var itemId = products.Add(new Accessory("Torba", "Torby", "", 3.45m, 4, "Marka"));
    Check("Sprzedaż części zapasu", sales.Sell(Load(itemId), 3, Rate(), guest).Total == 10.35m &&
        Load(itemId).Quantity == 1 && sales.GetRevenue(today.AddDays(-1), today) == 100.35m);
    Throws<SqliteException>("Klucze obce na nowym połączeniu", () => Sql("UPDATE Products SET DeliveryId=-1"));

    string legacy = Path.Combine(folder.FullName, "old.db");
    db = new Database(legacy);
    Sql("""
        CREATE TABLE Products(Id INTEGER PRIMARY KEY,Name TEXT,Category TEXT,Size TEXT,Color TEXT,
             Condition TEXT,Price REAL,Quantity INTEGER,Material TEXT,Season TEXT,ProductType TEXT);
        CREATE TABLE Sales(Id INTEGER PRIMARY KEY,SaleDate TEXT,Total REAL,CustomerName TEXT);
        CREATE TABLE SaleItems(Id INTEGER PRIMARY KEY,SaleId INTEGER REFERENCES Sales(Id),
             ProductId INTEGER REFERENCES Products(Id),Quantity INTEGER,UnitPrice REAL);
        INSERT INTO Products VALUES(11,'Bluza','A','XL','','Dobry',19.99,2,'Bawełna','Zima','Odzież');
        INSERT INTO Sales VALUES(3,'2026-10-10',19.99,NULL);
        INSERT INTO SaleItems VALUES(5,3,11,1,19.99);
        """);
    db.Initialize();
    db.Initialize();
    var historic = new DateTime(2026,10,10);
    Check("Migracja poprzedniego schematu i kopia zapasowa", File.Exists(legacy + ".bak") &&
        new ProductRepository(db).GetAll().Single() is Clothing { Price: 19.99m, Season: "Zima" } &&
        new SalesRepository(db).GetRevenue(historic, historic) == 19.99m);
    Console.WriteLine($"OK: {passed} testów");
}
finally { folder.Delete(true); }

void Check(string title, bool ok)
{
    if (!ok) throw new Exception("Błąd: " + title);
    Console.WriteLine($"{++passed,2}. OK  {title}");
}

void Throws<T>(string title, Action action) where T : Exception
{
    try { action(); }
    catch (T) { Check(title, true); return; }
    throw new Exception("Oczekiwano wyjątku: " + title);
}

sealed class TestClock : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => new(2025, 1, 6, 12, 0, 0, TimeSpan.Zero);
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}
