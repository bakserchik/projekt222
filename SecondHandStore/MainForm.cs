using System.Globalization;
using SecondHandStore.Data;
using SecondHandStore.Models;
using SecondHandStore.Services;

namespace SecondHandStore.UI;

public sealed class MainForm : Form
{
    private readonly ProductRepository products;
    private readonly DeliveryRepository deliveries;
    private readonly DiscountRepository discounts;
    private readonly SalesRepository sales;

    private readonly TabControl tabs = new() { Dock = DockStyle.Fill, Padding = new Point(24, 10) };
    private readonly DataGridView inventory = Ui.Grid(), batches = Ui.Grid(), week = Ui.Grid(), report = Ui.Grid();
    private readonly TextBox search = new()
    {
        Width = 250, PlaceholderText = "Nazwa lub kategoria", Margin = new Padding(0, 5, 10, 0)
    };
    private readonly ComboBox batchFilter = Ui.Choices(280), day = Ui.Choices(160);
    private readonly CheckBox available = new()
    {
        Text = "Tylko dostępne", AutoSize = true, Margin = new Padding(5, 7, 14, 0)
    };
    private readonly NumericUpDown percent = Ui.Number(0, 100);
    private readonly DateTimePicker from = Ui.Date(), to = Ui.Date();
    private readonly Label status = Ui.Label(""), summary = Ui.Label("", 680), banner = Ui.Label("", 325);
    private readonly Button sell, edit, remove;
    private List<Product> visibleProducts = new();
    private List<Delivery> allBatches = new();
    private List<Discount> schedule = new();
    private bool refreshing;

    private Product? Selected => inventory.CurrentRow is { Index: var index } && index >= 0
        && index < visibleProducts.Count ? visibleProducts[index] : null;
    private int? BatchId => (batchFilter.SelectedItem as Delivery)?.Id;
    private static string DayName(DayOfWeek value) => CultureInfo.CurrentCulture.TextInfo.ToTitleCase(
        CultureInfo.CurrentCulture.DateTimeFormat.GetDayName(value));

    public MainForm(Database database)
    {
        products = new ProductRepository(database);
        deliveries = new DeliveryRepository(database);
        discounts = new DiscountRepository(database);
        sales = new SalesRepository(database);
        Text = "SecondHandStore — obsługa sklepu";
        BackColor = Ui.Paper;
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(1160, 710);
        MinimumSize = new Size(940, 540);
        StartPosition = FormStartPosition.CenterScreen;

        sell = Ui.Button("Sprzedaj", 124, () => Run(Sell), true);
        edit = Ui.Button("Edytuj", 95, () => Run(() => Edit(Selected)));
        remove = Ui.Button("Usuń", 88, () => Run(Delete));
        remove.ForeColor = Ui.Red;
        BuildUi();
        inventory.SelectionChanged += (_, _) => EnableCommands();
        inventory.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) Run(() => Edit(Selected)); };
        batchFilter.SelectedIndexChanged += (_, _) => { if (!refreshing) Run(LoadInventory); };
        available.CheckedChanged += (_, _) => { if (!refreshing) Run(LoadInventory); };
        search.TextChanged += (_, _) => { if (!refreshing) Run(LoadInventory); };
        day.SelectedIndexChanged += (_, _) =>
        {
            if (day.SelectedIndex >= 0 && day.SelectedIndex < schedule.Count)
                percent.Value = schedule[day.SelectedIndex].Percentage;
        };
        week.CellClick += (_, e) => { if (e.RowIndex >= 0) day.SelectedIndex = e.RowIndex; };
        tabs.SelectedIndexChanged += (_, _) => Run(() => RefreshPage());
        Shown += (_, _) => Run(() => RefreshPage());
    }

    private void BuildUi()
    {
        var top = new Panel { Dock = DockStyle.Top, Height = 76, BackColor = Ui.Navy, Padding = new Padding(20, 0, 18, 0) };
        var title = Ui.Label("SecondHandStore");
        title.Dock = DockStyle.Fill;
        title.ForeColor = Color.White;
        title.Font = new Font("Segoe UI", 20, FontStyle.Bold);
        banner.ForeColor = Ui.Mint;
        banner.TextAlign = ContentAlignment.MiddleRight;
        banner.Dock = DockStyle.Right;
        top.Controls.Add(title);
        top.Controls.Add(banner);

        batchFilter.DropDownWidth = 420;
        var filters = Ui.Bar(search, batchFilter, available, Ui.Button("Wyczyść filtry", 128, () => Run(ClearFilters)));
        var actions = Ui.Bar(Ui.Button("+ Dodaj towar", 150, () => Run(() => Edit(null)), true),
            edit, remove, sell, Ui.Button("Odśwież", 105, () => Run(() => RefreshPage())));
        tabs.TabPages.Add(Ui.Page("Towary", inventory, filters, actions));
        tabs.TabPages.Add(Ui.Page("Dostawy", batches, Ui.Bar(
            Ui.Button("+ Nowa dostawa", 170, () => Run(NewDelivery), true),
            Ui.Button("Pokaż towary z partii", 195, () => Run(OpenBatch)),
            Ui.Button("Odśwież", 105, () => Run(() => RefreshPage())))));
        tabs.TabPages.Add(Ui.Page("Przeceny", week, Ui.Bar(
            Ui.Label("Dzień", 52), day, Ui.Label("Rabat (%)", 83), percent,
            Ui.Button("Zapisz rabat", 140, () => Run(SaveDiscount), true),
            Ui.Label("Wpisz 0, aby wyłączyć przecenę.", 275))));
        summary.Font = new Font("Segoe UI", 13, FontStyle.Bold);
        summary.ForeColor = Ui.Green;
        tabs.TabPages.Add(Ui.Page("Sprzedaż i utarg", report,
            Ui.Bar(Ui.Label("Od", 28), from, Ui.Label("Do", 28), to,
                Ui.Button("Pokaż raport", 144, () => Run(LoadReport), true),
                Ui.Button("Dzisiaj", 92, () => Run(() =>
                {
                    from.MaxDate = to.MaxDate = DateTime.Today;
                    from.Value = to.Value = DateTime.Today;
                    LoadReport();
                }))), Ui.Bar(summary)));
        status.Dock = DockStyle.Bottom;
        status.Height = 42;
        status.Padding = new Padding(17, 0, 12, 0);
        status.ForeColor = Ui.Muted;
        status.BackColor = Color.White;
        Controls.Add(tabs);
        Controls.Add(status);
        Controls.Add(top);
        EnableCommands();
    }

    private void Run(Action action)
    {
        try { action(); }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Sprawdź dane", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void EnableCommands()
    {
        edit.Enabled = remove.Enabled = Selected != null;
        sell.Enabled = Selected is { Quantity: > 0 };
    }

    private void RefreshPage(int? selectBatch = null)
    {
        refreshing = true;
        try
        {
            var today = DateTime.Today;
            var current = discounts.Get(today.DayOfWeek);
            banner.Text = $"{today:dd.MM.yyyy}    ·    Dzisiejszy rabat: {current.Percentage}%";
            int? id = selectBatch ?? BatchId;
            allBatches = deliveries.GetAll();
            batchFilter.Items.Clear();
            batchFilter.Items.Add("Wszystkie dostawy");
            foreach (var delivery in allBatches) batchFilter.Items.Add(delivery);
            batchFilter.SelectedIndex = allBatches.FindIndex(d => d.Id == id) + 1;
            switch (tabs.SelectedIndex)
            {
                case 0: LoadInventory(); break;
                case 1: LoadBatches(); break;
                case 2: LoadDiscounts(); break;
                case 3:
                    from.MaxDate = to.MaxDate = today;
                    LoadReport();
                    break;
            }
        }
        finally { refreshing = false; }
    }

    private void ClearFilters() => ResetFilters(null);

    private void ResetFilters(int? batchId)
    {
        refreshing = true;
        try
        {
            search.Clear();
            available.Checked = false;
            batchFilter.SelectedIndex = allBatches.FindIndex(d => d.Id == batchId) + 1;
        }
        finally { refreshing = false; }
        LoadInventory();
    }

    private void LoadInventory()
    {
        var today = DateTime.Today;
        var rate = discounts.Get(today.DayOfWeek);
        banner.Text = $"{today:dd.MM.yyyy}    ·    Dzisiejszy rabat: {rate.Percentage}%";
        visibleProducts = products.GetAll(search.Text, BatchId, available.Checked);
        var rows = visibleProducts.Select(p => new
        {
            p.Id, p.Name, Type = p.GetProductType(), p.Category, Details = p.GetDetails(),
            p.Color, p.Condition, Price = p.Price.ToString("N2"),
            Today = PricingService.Calculate(p, rate).ToString("N2"), p.Quantity, p.DeliveryId
        }).ToList();
        Ui.Bind(inventory, rows, ("ID", 49), ("Nazwa", 160), ("Typ", 110), ("Kategoria", 113),
            ("Szczegóły", 152), ("Kolor", 85), ("Stan", 83), ("Cena (zł)", 98),
            ("Dziś (zł)", 98), ("Szt.", 58), ("Partia", 71));
        EnableCommands();
        status.Text = rows.Count == 0
            ? "Brak wyników. Dodaj towar lub wyczyść filtry. Partie możesz utworzyć w zakładce Dostawy."
            : $"Pozycje: {rows.Count}    ·    Sztuki: {rows.Sum(x => (long)x.Quantity)}    ·    Dwuklik otwiera edycję towaru.";
    }

    private void Edit(Product? original)
    {
        int? filter = BatchId;
        int savedId = 0;
        if (!EditorDialog.EditProduct(this, original, allBatches, BatchId, value =>
        {
            if (original == null) products.Add(value);
            else products.Update(original, value);
            savedId = value.Id;
            if (filter != value.DeliveryId) filter = null;
        })) return;
        ResetFilters(filter);
        int index = visibleProducts.FindIndex(p => p.Id == savedId);
        if (index >= 0) inventory.CurrentCell = inventory.Rows[index].Cells[1];
        status.Text = original == null ? "Dodano towar." : "Zapisano zmiany.";
    }

    private void Delete()
    {
        var p = Selected;
        if (p == null || MessageBox.Show(this, $"Usunąć towar „{p.Name}” (#{p.Id})?", "Potwierdź usunięcie",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
        products.Delete(p);
        LoadInventory();
        status.Text = "Usunięto towar.";
    }

    private void Sell()
    {
        var p = Selected;
        if (p is not { Quantity: > 0 }) return;
        var rate = discounts.Get(DateTime.Today.DayOfWeek);
        decimal amount = 0;
        if (EditorDialog.Checkout(this, p, rate,
            (count, buyer) => amount = sales.Sell(p, count, rate, buyer).Total))
        {
            RefreshPage();
            status.Text = $"Zapisano sprzedaż: {amount:N2} zł. Sprawdź wynik w zakładce Sprzedaż i utarg.";
        }
    }

    private void LoadBatches()
    {
        var stock = products.GetAll().ToLookup(p => p.DeliveryId);
        var rows = allBatches.Select(d => new
        {
            d.Id, Date = d.DeliveryDate.ToString("dd.MM.yyyy"), d.Supplier.Name, d.Supplier.Contact,
            d.Notes, Stock = stock[d.Id].Sum(p => (long)p.Quantity)
        }).ToList();
        Ui.Bind(batches, rows, ("Partia", 70), ("Przyjęto", 120), ("Dostawca", 190),
            ("Kontakt", 160), ("Uwagi", 280), ("Pozostało (szt.)", 145));
        status.Text = "Wybierz partię i kliknij „Pokaż towary z partii”, aby dodać do niej towar lub sprawdzić zapas.";
    }

    private void NewDelivery()
    {
        using var dialog = new EditorDialog("Przyjęcie dostawy", 4);
        var name = dialog.TextField("Dostawca");
        var contact = dialog.TextField("Kontakt");
        var date = dialog.Field("Data przyjęcia", Ui.Date());
        var notes = dialog.TextField("Uwagi");
        int id = 0;
        if (!dialog.Confirm(this, "Zapisz dostawę", () =>
            id = deliveries.Add(new Supplier(name.Text, contact.Text), date.Value, notes.Text))) return;
        RefreshPage(id);
        int index = allBatches.FindIndex(d => d.Id == id);
        if (index >= 0) batches.CurrentCell = batches.Rows[index].Cells[0];
        status.Text = $"Przyjęto partię #{id}. Kliknij „Pokaż towary z partii”, a następnie „+ Dodaj towar”.";
    }

    private void OpenBatch()
    {
        if (batches.CurrentRow == null) return;
        int id = allBatches[batches.CurrentRow.Index].Id;
        search.Clear();
        available.Checked = false;
        tabs.SelectedIndex = 0;
        RefreshPage(id);
    }

    private void LoadDiscounts()
    {
        var selected = day.SelectedIndex;
        schedule = discounts.GetWeek();
        day.Items.Clear();
        foreach (var rule in schedule) day.Items.Add(DayName(rule.Day));
        day.SelectedIndex = selected < 0 ? schedule.FindIndex(d => d.Day == DateTime.Today.DayOfWeek) : selected;
        Ui.Bind(week, schedule.Select(r => new
        {
            Day = DayName(r.Day), Percentage = $"{r.Percentage}%",
            Example = $"{r.Apply(80m):N2} zł", Active = r.Day == DateTime.Today.DayOfWeek ? "Dzisiaj" : ""
        }).ToList(), ("Dzień tygodnia", 220), ("Rabat", 125), ("Przykład dla 80,00 zł", 265), ("Obowiązuje", 160));
        if (week.Rows.Count > day.SelectedIndex) week.CurrentCell = week.Rows[day.SelectedIndex].Cells[0];
        status.Text = "Każda stawka powtarza się co tydzień. Zmiana dotyczy tylko kolejnych sprzedaży.";
    }

    private void SaveDiscount()
    {
        var rule = new Discount(schedule[day.SelectedIndex].Day, (int)percent.Value);
        discounts.Save(rule);
        RefreshPage();
        status.Text = $"Zapisano rabat. {DayName(rule.Day)}: {rule.Percentage}%.";
    }

    private void LoadReport()
    {
        if (from.Value.Date > to.Value.Date)
        {
            report.DataSource = null;
            summary.Text = "Sprawdź zakres dat.";
            status.Text = "Data początkowa nie może być późniejsza od końcowej.";
            return;
        }
        var values = sales.GetSales(from.Value, to.Value);
        Ui.Bind(report, values.Select(s => new
        {
            s.Id, Date = s.SaleDate.ToString("dd.MM.yyyy HH:mm:ss"), s.Description,
            Buyer = s.Customer.FullName, Total = $"{s.Total:N2} zł"
        }).ToList(), ("Nr", 70), ("Data i godzina", 200), ("Towar × szt. (rabat)", 335),
            ("Klient", 160), ("Kwota", 135));
        summary.Text = $"Utarg: {values.Sum(s => s.Total):N2} zł     ·     Liczba transakcji: {values.Count}";
        status.Text = $"Okres raportu: {from.Value:dd.MM.yyyy} – {to.Value:dd.MM.yyyy}. Kwoty po rabacie.";
    }
}
