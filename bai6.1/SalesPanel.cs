using RetailSalesSystem.BUS;
using RetailSalesSystem.DAL;
using RetailSalesSystem.DTO;

namespace RetailSalesSystem.GUI;

public class SalesPanel : UserControl
{
    readonly ComboBox cboNV = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 230 };
    readonly ComboBox cboKH = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 300 };
    readonly ComboBox cboSP = new()
    {
        DropDownStyle = ComboBoxStyle.DropDown, Width = 420,
        AutoCompleteMode = AutoCompleteMode.SuggestAppend, AutoCompleteSource = AutoCompleteSource.ListItems
    };
    readonly NumericUpDown nudSL = new() { Minimum = 1, Maximum = 10000, Value = 1, Width = 70 };
    readonly BindingList<ChiTietHoaDonDTO> _cart = new();
    readonly DataGridView grid = new();
    readonly Label lblTong = new() { AutoSize = true, Font = new Font("Segoe UI", 12, FontStyle.Bold), Margin = new Padding(3, 8, 20, 0) };
    readonly Label lblDiem = new() { AutoSize = true, Margin = new Padding(3, 11, 20, 0) };

    public SalesPanel()
    {
        Dock = DockStyle.Fill;
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(8) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var f1 = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
        f1.Controls.AddRange(new Control[] { Lbl("Nhân viên:"), cboNV, Lbl("Khách hàng:"), cboKH });
        var f2 = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
        f2.Controls.AddRange(new Control[] { Lbl("Sản phẩm / mã vạch (Enter):"), cboSP, Lbl("SL:"), nudSL, Btn("Thêm vào giỏ", (s, e) => AddToCart()) });

        grid.Dock = DockStyle.Fill;
        grid.AutoGenerateColumns = false;
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.MultiSelect = false;
        grid.RowHeadersVisible = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.BackgroundColor = SystemColors.Window;
        grid.Columns.Add(Col("Mã SP", "MaSP", 60));
        grid.Columns.Add(Col("Tên sản phẩm", "TenSP", 200));
        grid.Columns.Add(Col("SL", "SoLuong", 40));
        grid.Columns.Add(Col("Đơn giá", "DonGia", 80, "N0"));
        grid.Columns.Add(Col("Thành tiền", "ThanhTien", 90, "N0"));
        grid.DataSource = _cart;

        var bottom = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
        bottom.Controls.AddRange(new Control[]
        {
            lblTong, lblDiem,
            Btn("Xóa dòng chọn", (s, e) => RemoveSelected()),
            Btn("Xóa giỏ", (s, e) => { _cart.Clear(); UpdateTotals(); }),
            Btn("THANH TOÁN", (s, e) => Pay()),
        });

        root.Controls.Add(f1, 0, 0);
        root.Controls.Add(f2, 0, 1);
        root.Controls.Add(grid, 0, 2);
        root.Controls.Add(bottom, 0, 3);
        Controls.Add(root);

        cboKH.SelectedIndexChanged += (s, e) => UpdateTotals();
        cboSP.KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; AddToCart(); } // máy quét mã vạch gõ mã + Enter
        };
        ReloadLookups();
        UpdateTotals();
    }

    static Label Lbl(string t) => new() { Text = t, AutoSize = true, Margin = new Padding(8, 7, 3, 0) };
    static Button Btn(string t, EventHandler h)
    {
        var b = new Button { Text = t, AutoSize = true, MinimumSize = new Size(100, 30) };
        b.Click += h;
        return b;
    }
    static DataGridViewTextBoxColumn Col(string h, string p, float w, string fmt = null)
    {
        var c = new DataGridViewTextBoxColumn { HeaderText = h, DataPropertyName = p, FillWeight = w };
        if (fmt != null) { c.DefaultCellStyle.Format = fmt; c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight; }
        return c;
    }

    /// <summary>Nạp lại danh sách NV/KH/SP (gọi khi mở tab để thấy dữ liệu và tồn kho mới).</summary>
    public void ReloadLookups()
    {
        try
        {
            var nv = cboNV.SelectedValue; var kh = cboKH.SelectedValue;
            cboNV.DataSource = NhanVienBUS.GetAll();
            cboNV.DisplayMember = "Display"; cboNV.ValueMember = "MaNV";
            if (nv != null) cboNV.SelectedValue = nv;

            var khs = KhachHangBUS.GetAll();
            khs.Insert(0, new KhachHangDTO { MaKH = 0 });
            cboKH.DataSource = khs;
            cboKH.DisplayMember = "Display"; cboKH.ValueMember = "MaKH";
            if (kh != null) cboKH.SelectedValue = kh;

            cboSP.DataSource = SanPhamBUS.GetAll();
            cboSP.DisplayMember = "Display"; cboSP.ValueMember = "MaSP";
            cboSP.SelectedIndex = -1;
        }
        catch (SqlException ex) { MessageBox.Show(DbHelper.Describe(ex)); }
    }

    SanPhamDTO FindByCode(string code) =>
        (cboSP.DataSource as List<SanPhamDTO>)?.FirstOrDefault(p => p.MaSP.Equals((code ?? "").Trim(), StringComparison.OrdinalIgnoreCase));

    void AddToCart()
    {
        var sp = cboSP.SelectedItem as SanPhamDTO ?? FindByCode(cboSP.Text);
        if (sp == null) { MessageBox.Show("Hãy chọn hoặc quét mã sản phẩm hợp lệ."); return; }
        int sl = (int)nudSL.Value;
        var line = _cart.FirstOrDefault(x => x.MaSP == sp.MaSP);
        int total = sl + (line?.SoLuong ?? 0);
        if (total > sp.SoLuongTon)
        {
            MessageBox.Show($"Tồn kho của {sp.MaSP} chỉ còn {sp.SoLuongTon}.", "Không đủ hàng", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (line == null)
            _cart.Add(new ChiTietHoaDonDTO { MaSP = sp.MaSP, TenSP = sp.TenSP, SoLuong = sl, DonGia = sp.GiaBan });
        else { line.SoLuong = total; _cart.ResetItem(_cart.IndexOf(line)); }
        nudSL.Value = 1;
        cboSP.SelectedIndex = -1; cboSP.Text = "";
        cboSP.Focus();
        UpdateTotals();
    }

    void RemoveSelected()
    {
        if (grid.CurrentRow?.DataBoundItem is ChiTietHoaDonDTO l) { _cart.Remove(l); UpdateTotals(); }
    }

    void UpdateTotals()
    {
        decimal tong = _cart.Sum(x => x.ThanhTien);
        var kh = cboKH.SelectedItem as KhachHangDTO;
        bool coKhach = kh != null && kh.MaKH != 0;
        lblTong.Text = $"Tổng tiền: {tong:N0} đ";
        lblDiem.Text = coKhach ? $"Điểm tích lũy được cộng: {HoaDonBUS.TinhDiem(tong)}" : "Điểm tích lũy: 0 (khách lẻ)";
    }

    void Pay()
    {
        if (_cart.Count == 0) { MessageBox.Show("Giỏ hàng trống."); return; }
        if (cboNV.SelectedItem is not NhanVienDTO nv) { MessageBox.Show("Chưa có nhân viên bán hàng. Hãy thêm ở tab Nhân viên."); return; }
        var kh = cboKH.SelectedItem as KhachHangDTO;
        var hd = new HoaDonDTO
        {
            MaNV = nv.MaNV,
            MaKH = kh != null && kh.MaKH != 0 ? (int?)kh.MaKH : null,
            ChiTiet = _cart.ToList()
        };
        if (MessageBox.Show($"Thanh toán {_cart.Sum(x => x.ThanhTien):N0} đ?", "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        try
        {
            int id = HoaDonBUS.ThanhToan(hd);
            MessageBox.Show($"Thanh toán thành công. Hóa đơn #{id}\nTổng tiền: {hd.TongTien:N0} đ\nĐiểm cộng: {hd.DiemCong}", "Thành công");
            _cart.Clear();
            ReloadLookups();
            UpdateTotals();
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            // Giao dịch đã Rollback: tồn kho/điểm/hóa đơn không thay đổi
            MessageBox.Show(ex.Message + "\n(Giao dịch đã được hoàn tác.)", "Không thể thanh toán", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            ReloadLookups();
        }
        catch (SqlException ex) { MessageBox.Show(DbHelper.Describe(ex), "Lỗi CSDL", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }
}
