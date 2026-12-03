using HrmPayroll.BUS;
using HrmPayroll.DAL;

namespace HrmPayroll.GUI;

public class PayrollPanel : UserControl
{
    static readonly Dictionary<string, string> Hdr = new()
    {
        ["MaNV"] = "Mã NV", ["HoTen"] = "Họ tên", ["LuongCoBan"] = "Lương cơ bản", ["HeSoLuong"] = "Hệ số",
        ["SoNgayCong"] = "Ngày công", ["SoGioOT"] = "Giờ OT", ["ThucLinh"] = "Thực lĩnh", ["ThangNam"] = "Tháng"
    };

    readonly ComboBox cboThang = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 60 };
    readonly NumericUpDown nudNam = new() { Minimum = 2000, Maximum = 2100, Value = DateTime.Today.Year, Width = 75 };
    readonly BindingSource _bsCC = new();
    readonly DataGridView gridCC = new(), gridLuong = new();
    readonly Label lblLock = new() { AutoSize = true, ForeColor = Color.Firebrick, Font = new Font("Segoe UI", 9, FontStyle.Bold), Margin = new Padding(12, 8, 3, 0) };
    readonly Button btnSave, btnChot;
    readonly ChamCongBUS _cc = new();
    bool _locked;

    string ThangNam => ChamCongBUS.ThangNam(cboThang.SelectedIndex + 1, (int)nudNam.Value);

    public PayrollPanel()
    {
        Dock = DockStyle.Fill;
        for (int m = 1; m <= 12; m++) cboThang.Items.Add(m.ToString("00"));
        cboThang.SelectedIndex = DateTime.Today.Month - 1;

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(8) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 45));

        btnSave = Btn("Lưu chấm công", (s, e) => SaveCC());
        btnChot = Btn("Chốt lương tháng", (s, e) => Chot());
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
        top.Controls.AddRange(new Control[]
        {
            Lbl("Tháng:"), cboThang, Lbl("Năm:"), nudNam,
            Btn("Tải chấm công", (s, e) => LoadCC()), btnSave,
            Btn("Xem trước lương", (s, e) => Preview()), btnChot, lblLock
        });

        SetupGridCC();
        gridLuong.Dock = DockStyle.Fill;
        gridLuong.ReadOnly = true;
        gridLuong.AllowUserToAddRows = false;
        gridLuong.RowHeadersVisible = false;
        gridLuong.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        gridLuong.BackgroundColor = SystemColors.Window;

        root.Controls.Add(top, 0, 0);
        root.Controls.Add(Lbl("Bảng chấm công (nhập trực tiếp Ngày công / Giờ OT trên lưới):"), 0, 1);
        root.Controls.Add(gridCC, 0, 2);
        root.Controls.Add(Lbl("Bảng lương:"), 0, 3);
        root.Controls.Add(gridLuong, 0, 4);
        Controls.Add(root);

        cboThang.SelectedIndexChanged += (s, e) => LoadCC();
        nudNam.ValueChanged += (s, e) => LoadCC();
        LoadCC();
    }

    static Label Lbl(string t) => new() { Text = t, AutoSize = true, Margin = new Padding(8, 7, 3, 0) };

    static Button Btn(string t, EventHandler h)
    {
        var b = new Button { Text = t, AutoSize = true, MinimumSize = new Size(100, 30) };
        b.Click += h;
        return b;
    }

    static DataGridViewTextBoxColumn Col(string h, string p, float w, bool ro, string fmt = null)
    {
        var c = new DataGridViewTextBoxColumn { HeaderText = h, DataPropertyName = p, FillWeight = w, ReadOnly = ro };
        if (fmt != null) c.DefaultCellStyle.Format = fmt;
        return c;
    }

    void SetupGridCC()
    {
        gridCC.Dock = DockStyle.Fill;
        gridCC.AutoGenerateColumns = false;
        gridCC.AllowUserToAddRows = false;
        gridCC.AllowUserToDeleteRows = false;
        gridCC.RowHeadersVisible = false;
        gridCC.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        gridCC.BackgroundColor = SystemColors.Window;
        gridCC.Columns.Add(Col("Mã NV", "MaNV", 50, true));
        gridCC.Columns.Add(Col("Họ tên", "HoTen", 150, true));
        gridCC.Columns.Add(Col("Tháng", "ThangNam", 60, true));
        gridCC.Columns.Add(Col("Số ngày công", "SoNgayCong", 80, false));
        gridCC.Columns.Add(Col("Số giờ OT", "SoGioOT", 80, false));
        gridCC.DataSource = _bsCC;

        gridCC.CellValidating += (s, e) =>
        {
            if (e.RowIndex < 0 || _locked) return;
            string name = gridCC.Columns[e.ColumnIndex].DataPropertyName;
            if (name != "SoNgayCong" && name != "SoGioOT") return;
            string err = null;
            if (!Num.TryDbl(e.FormattedValue?.ToString(), out var v)) err = "Phải nhập số.";
            else if (name == "SoNgayCong" && (v < 0 || v > 31)) err = "Số ngày công phải trong khoảng 0-31.";
            else if (name == "SoGioOT" && v < 0) err = "Số giờ OT không được âm.";
            gridCC.Rows[e.RowIndex].ErrorText = err ?? "";
            if (err != null) e.Cancel = true;
        };
        gridCC.CellEndEdit += (s, e) => { if (e.RowIndex >= 0) gridCC.Rows[e.RowIndex].ErrorText = ""; };
        gridCC.DataError += (s, e) => e.ThrowException = false;
    }

    void ApplyLock()
    {
        foreach (DataGridViewColumn c in gridCC.Columns)
            c.ReadOnly = _locked || c.DataPropertyName is "MaNV" or "HoTen" or "ThangNam";
        btnSave.Enabled = btnChot.Enabled = !_locked;
        lblLock.Text = _locked ? $"Tháng {ThangNam} ĐÃ CHỐT LƯƠNG - chấm công bị khóa" : "";
    }

    bool HasPending() => (_bsCC.DataSource as DataTable)?.GetChanges() != null;

    void LoadCC()
    {
        try
        {
            string t = ThangNam;
            _locked = _cc.IsLocked(t);
            _bsCC.DataSource = _cc.Load(t);
            ApplyLock();
            ShowLuong(_locked ? LuongBUS.BangLuong(t) : null);
        }
        catch (SqlException ex) { MessageBox.Show(DbHelper.Describe(ex), "Lỗi CSDL", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    void SaveCC()
    {
        gridCC.EndEdit();
        _bsCC.EndEdit();
        try
        {
            int n = _cc.Save(ThangNam, (DataTable)_bsCC.DataSource);
            MessageBox.Show(n == 0 ? "Không có thay đổi nào cần lưu." : $"Đã đồng bộ {n} dòng chấm công về SQL Server.");
            LoadCC();
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        { MessageBox.Show(ex.Message, "Không thể lưu", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        catch (SqlException ex) { MessageBox.Show(DbHelper.Describe(ex), "Lỗi CSDL", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    void Preview()
    {
        gridCC.EndEdit(); _bsCC.EndEdit();
        if (HasPending()) { MessageBox.Show("Còn thay đổi chưa lưu. Hãy bấm \"Lưu chấm công\" trước."); return; }
        try
        {
            var dt = LuongBUS.Preview(ThangNam);
            if (dt.Rows.Count == 0) { MessageBox.Show("Tháng này chưa có dữ liệu chấm công được lưu."); return; }
            ShowLuong(dt);
        }
        catch (SqlException ex) { MessageBox.Show(DbHelper.Describe(ex), "Lỗi CSDL", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    void Chot()
    {
        gridCC.EndEdit(); _bsCC.EndEdit();
        if (HasPending()) { MessageBox.Show("Còn thay đổi chưa lưu. Hãy bấm \"Lưu chấm công\" trước khi chốt."); return; }
        if (MessageBox.Show($"Chốt lương tháng {ThangNam}? Sau khi chốt không thể sửa chấm công.", "Xác nhận",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        try
        {
            int n = LuongBUS.Chot(ThangNam);
            MessageBox.Show($"Đã chốt lương cho {n} nhân viên.");
            LoadCC();
        }
        catch (InvalidOperationException ex)
        { MessageBox.Show(ex.Message + "\n(Giao dịch đã được hoàn tác.)", "Không thể chốt lương", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        catch (SqlException ex) { MessageBox.Show(DbHelper.Describe(ex), "Lỗi CSDL", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    void ShowLuong(DataTable dt)
    {
        gridLuong.DataSource = dt;
        if (dt == null) return;
        foreach (DataGridViewColumn c in gridLuong.Columns)
        {
            if (Hdr.TryGetValue(c.DataPropertyName, out var h)) c.HeaderText = h;
            if (c.ValueType == typeof(decimal)) c.DefaultCellStyle.Format = "N0";
        }
    }
}
