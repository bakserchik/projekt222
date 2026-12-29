namespace SecondHandStore.UI;

internal static class Ui
{
    internal static readonly Color Green = Color.FromArgb(23, 89, 72);
    internal static readonly Color Navy = Color.FromArgb(24, 52, 47);
    internal static readonly Color Mint = Color.FromArgb(218, 239, 228);
    internal static readonly Color Paper = Color.FromArgb(244, 247, 245);
    internal static readonly Color Ink = Color.FromArgb(28, 48, 43);
    internal static readonly Color Muted = Color.FromArgb(74, 99, 92);
    internal static readonly Color Red = Color.FromArgb(152, 49, 42);

    internal static Label Label(string text, int width = 100) => new()
    {
        Text = text, ForeColor = Ink, TextAlign = ContentAlignment.MiddleLeft,
        Width = width, Height = 32, AutoEllipsis = true, Margin = new Padding(2, 2, 6, 2)
    };

    internal static Button Button(string title, int width, Action action, bool primary = false)
    {
        var button = new Button
        {
            Text = title, Width = width, Height = 34, FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand, Margin = new Padding(0, 2, 8, 2),
            BackColor = primary ? Green : Color.White, ForeColor = primary ? Color.White : Green,
            UseVisualStyleBackColor = false
        };
        button.FlatAppearance.BorderColor = primary ? Green : Color.FromArgb(194, 211, 204);
        button.Click += (_, _) => action();
        return button;
    }

    internal static ComboBox Choices(int width) => new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList, Width = width, IntegralHeight = true,
        Margin = new Padding(0, 5, 10, 0)
    };

    internal static DateTimePicker Date() => new()
    {
        Format = DateTimePickerFormat.Short, Width = 140, Margin = new Padding(0, 5, 8, 0),
        Value = DateTime.Today, MaxDate = DateTime.Today
    };

    internal static NumericUpDown Number(decimal min, decimal max, int digits = 0) => new()
    {
        Minimum = min, Maximum = max, DecimalPlaces = digits, Value = min,
        TextAlign = HorizontalAlignment.Right, Width = 100, Margin = new Padding(0, 5, 9, 0)
    };

    internal static FlowLayoutPanel Bar(params Control[] controls)
    {
        var row = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true, Margin = new Padding(0, 0, 0, 8), Padding = new Padding(0, 3, 0, 3)
        };
        row.Controls.AddRange(controls);
        return row;
    }

    internal static DataGridView Grid()
    {
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill, Margin = Padding.Empty, ReadOnly = true,
            AutoGenerateColumns = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false, RowHeadersVisible = false, MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect, EnableHeadersVisualStyles = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White, BorderStyle = BorderStyle.None,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            GridColor = Color.FromArgb(225, 233, 228), ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
            ColumnHeadersHeight = 39,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
        };
        grid.RowTemplate.Height = 36;
        grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Navy, ForeColor = Color.White, SelectionBackColor = Navy,
            SelectionForeColor = Color.White, Padding = new Padding(4, 0, 0, 0)
        };
        grid.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.White, ForeColor = Ink, SelectionBackColor = Mint,
            SelectionForeColor = Navy, Padding = new Padding(4, 0, 4, 0)
        };
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(249, 251, 249);
        return grid;
    }

    internal static void Bind<T>(DataGridView grid, List<T> rows, params (string title, int width)[] columns)
    {
        grid.DataSource = rows;
        for (int i = 0; i < columns.Length && i < grid.Columns.Count; i++)
        {
            var column = grid.Columns[i];
            column.HeaderText = columns[i].title;
            column.MinimumWidth = Math.Min(110, columns[i].width);
            column.FillWeight = columns[i].width;
            column.SortMode = DataGridViewColumnSortMode.NotSortable;
        }
    }

    internal static TabPage Page(string name, DataGridView grid, params Control[] tools)
    {
        var page = new TabPage(name) { BackColor = Paper, Padding = new Padding(15) };
        var panel = new TableLayoutPanel { ColumnCount = 1, RowCount = tools.Length + 1, Dock = DockStyle.Fill };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < tools.Length; i++)
        {
            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            panel.Controls.Add(tools[i], 0, i);
        }
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.Controls.Add(grid, 0, tools.Length);
        page.Controls.Add(panel);
        return page;
    }
}
