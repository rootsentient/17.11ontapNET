using RetailSalesSystem.DAL;

namespace RetailSalesSystem.GUI;

public record FieldDef(string Key, string Label, bool IsKey = false, bool ReadOnly = false,
    Func<DataTable> Lookup = null, string ValueMember = null, string DisplayMember = null);

/// <summary>Màn hình CRUD dùng chung: tìm kiếm + nhập liệu + lưới. Nghiệp vụ nằm ở BUS (qua delegate).</summary>
public class CrudPanel : UserControl
{
    readonly FieldDef[] _fields;
    readonly FieldDef _key;
    readonly Func<string, DataTable> _load;
    readonly Action<Dictionary<string, string>> _insert, _update;
    readonly Action<string> _delete;
    readonly Dictionary<string, Control> _inputs = new();
    readonly DataGridView _grid = new();
    readonly TextBox _txtSearch = new() { Width = 280 };
    bool _loading;

    public CrudPanel(FieldDef[] fields, Func<string, DataTable> load,
        Action<Dictionary<string, string>> insert, Action<Dictionary<string, string>> update, Action<string> delete)
    {
        _fields = fields; _load = load; _insert = insert; _update = update; _delete = delete;
        _key = fields.First(f => f.IsKey);
        Dock = DockStyle.Fill;

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(8) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 3; i++) root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var search = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
        search.Controls.Add(new Label { Text = "Tìm kiếm:", AutoSize = true, Margin = new Padding(3, 7, 3, 0) });
        search.Controls.Add(_txtSearch);

        var input = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 4 };
        input.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        input.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        input.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        input.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        for (int i = 0; i < fields.Length; i++)
        {
            var f = fields[i];
            Control c;
            if (f.Lookup != null) c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            else c = new TextBox { ReadOnly = f.ReadOnly };
            c.Dock = DockStyle.Fill;
            _inputs[f.Key] = c;
            input.Controls.Add(new Label { Text = f.Label + ":", AutoSize = true, Anchor = AnchorStyles.Left }, (i % 2) * 2, i / 2);
            input.Controls.Add(c, (i % 2) * 2 + 1, i / 2);
        }
        BindLookups();

        var btns = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
        btns.Controls.AddRange(new Control[]
        {
            Btn("Thêm", (s, e) => Run(() => _insert(Values()))),
            Btn("Sửa", (s, e) => { if (NeedKey()) Run(() => _update(Values())); }),
            Btn("Xóa", (s, e) => DeleteClick()),
            Btn("Làm mới", (s, e) => ClearInputs()),
        });

        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.MultiSelect = false;
        _grid.RowHeadersVisible = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.BackgroundColor = SystemColors.Window;

        root.Controls.Add(search, 0, 0);
        root.Controls.Add(input, 0, 1);
        root.Controls.Add(btns, 0, 2);
        root.Controls.Add(_grid, 0, 3);
        Controls.Add(root);

        _txtSearch.TextChanged += (s, e) => RefreshData();
        _grid.SelectionChanged += (s, e) => LoadFromRow();
        RefreshData();
    }

    static Button Btn(string text, EventHandler h)
    {
        var b = new Button { Text = text, AutoSize = true, MinimumSize = new Size(90, 30) };
        b.Click += h;
        return b;
    }

    void BindLookups()
    {
        foreach (var f in _fields.Where(f => f.Lookup != null))
        {
            var cb = (ComboBox)_inputs[f.Key];
            cb.DataSource = f.Lookup();
            cb.ValueMember = f.ValueMember;
            cb.DisplayMember = f.DisplayMember;
        }
    }

    /// <summary>Gọi khi chuyển tab để cập nhật combobox (VD: phòng ban mới thêm).</summary>
    public void ReloadLookups()
    {
        if (_fields.All(f => f.Lookup == null)) return;
        _loading = true;
        try { BindLookups(); } catch (SqlException ex) { MessageBox.Show(DbHelper.Describe(ex)); }
        _loading = false;
    }

    public void RefreshData()
    {
        _loading = true;
        try
        {
            _grid.DataSource = _load(_txtSearch.Text.Trim());
            foreach (var f in _fields)
            {
                var col = _grid.Columns[f.Key];
                if (col == null) continue;
                col.HeaderText = f.Label;
                if (f.Lookup != null) col.Visible = false;
            }
            foreach (DataGridViewColumn c in _grid.Columns)
            {
                if (c.ValueType == typeof(decimal)) c.DefaultCellStyle.Format = "N0";
                else if (c.ValueType == typeof(DateTime)) c.DefaultCellStyle.Format = "dd/MM/yyyy";
            }
            _grid.ClearSelection();
        }
        catch (SqlException ex) { MessageBox.Show(DbHelper.Describe(ex), "Lỗi CSDL", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        finally { _loading = false; }
    }

    static string Fmt(object v) => v switch
    {
        DateTime d => d.ToString("dd/MM/yyyy"),
        decimal m => m.ToString("0.##"),
        double f => f.ToString("0.##"),
        null => "",
        _ => v.ToString()
    };

    void LoadFromRow()
    {
        if (_loading || _grid.SelectedRows.Count == 0) return;
        var row = _grid.SelectedRows[0];
        foreach (var f in _fields)
        {
            object v = row.Cells[f.Key].Value;
            if (_inputs[f.Key] is ComboBox cb)
            {
                if (v == null || v is DBNull) cb.SelectedIndex = -1; else cb.SelectedValue = v;
            }
            else _inputs[f.Key].Text = Fmt(v);
        }
        if (!_key.ReadOnly) ((TextBox)_inputs[_key.Key]).ReadOnly = true; // khóa không đổi mã khi đang sửa
    }

    Dictionary<string, string> Values() => _fields.ToDictionary(f => f.Key, f =>
        _inputs[f.Key] is ComboBox cb ? (cb.SelectedValue?.ToString() ?? "") : _inputs[f.Key].Text);

    void ClearInputs()
    {
        foreach (var f in _fields)
        {
            if (_inputs[f.Key] is ComboBox cb) cb.SelectedIndex = cb.Items.Count > 0 ? 0 : -1;
            else _inputs[f.Key].Text = "";
        }
        if (!_key.ReadOnly) ((TextBox)_inputs[_key.Key]).ReadOnly = false;
        _grid.ClearSelection();
    }

    bool NeedKey()
    {
        if (_inputs[_key.Key].Text.Trim() != "") return true;
        MessageBox.Show("Hãy chọn một dòng trong danh sách.");
        return false;
    }

    void DeleteClick()
    {
        if (!NeedKey()) return;
        if (MessageBox.Show("Xác nhận xóa bản ghi này?", "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        Run(() => _delete(_inputs[_key.Key].Text.Trim()));
    }

    void Run(Action action)
    {
        try { action(); RefreshData(); ClearInputs(); }
        catch (ArgumentException ex) { MessageBox.Show(ex.Message, "Dữ liệu không hợp lệ", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        catch (SqlException ex) { MessageBox.Show(DbHelper.Describe(ex), "Lỗi CSDL", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }
}
