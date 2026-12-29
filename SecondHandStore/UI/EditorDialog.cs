using SecondHandStore.Models;
using SecondHandStore.Services;

namespace SecondHandStore.UI;

// Wspólny układ okien edycji. Walidacja odbywa się przed zamknięciem formularza.
internal sealed class EditorDialog : Form
{
    private readonly TableLayoutPanel fields = new()
    {
        ColumnCount = 2, AutoSize = true, Dock = DockStyle.Top,
        AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(14, 12, 14, 10)
    };

    public EditorDialog(string title, int rowCount)
    {
        Text = title;
        Font = new Font("Segoe UI", 10);
        BackColor = Ui.Paper;
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        MinimizeBox = MaximizeBox = false;
        ClientSize = new Size(530, Math.Min(610, 98 + rowCount * 40));
        MinimumSize = new Size(420, 220);
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 156));
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        scroll.Controls.Add(fields);
        Controls.Add(scroll);
    }

    public T Field<T>(string title, T control) where T : Control
    {
        int i = fields.RowCount;
        fields.RowCount = i + 1;
        fields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var label = Ui.Label(title, 145);
        label.Anchor = AnchorStyles.Left;
        control.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        control.Margin = new Padding(3, 5, 3, 5);
        fields.Controls.Add(label, 0, i);
        fields.Controls.Add(control, 1, i);
        return control;
    }

    public TextBox TextField(string title, string value = "") =>
        Field(title, new TextBox { Text = value, MaxLength = 160 });

    public bool Confirm(IWin32Window owner, string action, Action save)
    {
        var ok = Ui.Button(action, 178, () =>
        {
            try { save(); DialogResult = DialogResult.OK; }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Nie zapisano zmian", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }, true);
        var cancel = Ui.Button("Anuluj", 110, () => DialogResult = DialogResult.Cancel);
        cancel.DialogResult = DialogResult.Cancel;
        var bar = Ui.Bar(ok, cancel);
        bar.FlowDirection = FlowDirection.RightToLeft;
        bar.Dock = DockStyle.Bottom;
        bar.WrapContents = false;
        bar.Padding = new Padding(10);
        Controls.Add(bar);
        AcceptButton = ok;
        CancelButton = cancel;
        return ShowDialog(owner) == DialogResult.OK;
    }

    public static bool EditProduct(IWin32Window owner, Product? product, List<Delivery> batches,
        int? defaultBatch, Action<Product> save)
    {
        using var dialog = new EditorDialog(product == null ? "Nowy towar" : $"Edycja towaru #{product.Id}", 12);
        var type = dialog.Field("Typ towaru", Ui.Choices(280));
        type.Items.AddRange(new object[] { "Odzież", "Akcesorium" });
        type.SelectedIndex = product is Accessory ? 1 : 0;
        var batch = dialog.Field("Dostawa", Ui.Choices(280));
        batch.DropDownWidth = 410;
        batch.Items.Add("Bez przypisanej dostawy");
        foreach (var delivery in batches) batch.Items.Add(delivery);
        int? selected = product == null ? defaultBatch : product.DeliveryId;
        batch.SelectedIndex = batches.FindIndex(d => d.Id == selected) + 1;
        var name = dialog.TextField("Nazwa", product?.Name ?? "");
        var category = dialog.TextField("Kategoria", product?.Category ?? "");
        var color = dialog.TextField("Kolor", product?.Color ?? "");
        var state = dialog.TextField("Stan", product?.Condition ?? "Dobry");
        var size = dialog.TextField("Rozmiar", product is Clothing c ? c.Size : "");
        var material = dialog.TextField("Materiał", (product as Clothing)?.Material ?? "");
        var season = dialog.TextField("Sezon", (product as Clothing)?.Season ?? "");
        var brand = dialog.TextField("Marka", (product as Accessory)?.Brand ?? "");
        var price = dialog.Field("Cena (zł)", Ui.Number(0, Math.Max(9999999.99m, product?.Price ?? 0), 2));
        price.Value = product?.Price ?? 0;
        var stock = dialog.Field("Liczba sztuk", Ui.Number(0, Math.Max(999999, product?.Quantity ?? 0)));
        stock.Value = product?.Quantity ?? 1;
        void AdjustFields()
        {
            bool clothing = type.SelectedIndex == 0;
            size.Enabled = material.Enabled = season.Enabled = clothing;
            brand.Enabled = !clothing;
        }
        type.SelectedIndexChanged += (_, _) => AdjustFields();
        AdjustFields();
        dialog.Shown += (_, _) => name.Focus();
        return dialog.Confirm(owner, "Zapisz towar", () =>
        {
            int? id = (batch.SelectedItem as Delivery)?.Id;
            Product edited = type.SelectedIndex == 0
                ? new Clothing(name.Text, category.Text, size.Text, color.Text, state.Text, price.Value,
                    (int)stock.Value, material.Text, season.Text, id)
                : new Accessory(name.Text, category.Text, color.Text, price.Value,
                    (int)stock.Value, brand.Text, state.Text, id);
            save(edited);
        });
    }

    public static bool Checkout(IWin32Window owner, Product product, Discount discount, Action<int, Customer> sell)
    {
        using var dialog = new EditorDialog("Sprzedaż", 6);
        decimal unit = PricingService.Calculate(product, discount);
        dialog.Field("Towar", Ui.Label(product.Name));
        dialog.Field("Cena regularna", Ui.Label($"{product.Price:N2} zł"));
        dialog.Field("Po rabacie", Ui.Label($"{unit:N2} zł / szt.  (rabat {discount.Percentage}%)"));
        var count = dialog.Field("Liczba sztuk", Ui.Number(1, product.Quantity));
        var buyer = dialog.TextField("Klient (opcjonalnie)");
        buyer.PlaceholderText = "Gość";
        var total = dialog.Field("Do zapłaty", Ui.Label($"{unit:N2} zł"));
        total.Font = new Font(dialog.Font, FontStyle.Bold);
        total.ForeColor = Ui.Green;
        count.ValueChanged += (_, _) => total.Text = $"{unit * count.Value:N2} zł";
        return dialog.Confirm(owner, "Potwierdź sprzedaż", () => sell((int)count.Value, new Customer(buyer.Text)));
    }
}
