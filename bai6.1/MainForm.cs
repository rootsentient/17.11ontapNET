using RetailSalesSystem.BUS;
using RetailSalesSystem.DTO;

namespace RetailSalesSystem.GUI;

public class MainForm : Form
{
    readonly TabControl _tabs = new() { Dock = DockStyle.Fill };
    readonly SalesPanel _sales = new();
    readonly ReportPanel _report = new();

    public MainForm()
    {
        Text = "Retail Sales System - SalesDB";
        Size = new Size(1150, 720);
        MinimumSize = new Size(900, 600);
        StartPosition = FormStartPosition.CenterScreen;

        var products = new CrudPanel(new[]
        {
            new FieldDef("MaSP", "Mã SP / mã vạch", true), new FieldDef("TenSP", "Tên SP"),
            new FieldDef("GiaBan", "Giá bán"), new FieldDef("SoLuongTon", "Tồn kho"),
        }, SanPhamBUS.Search, d => SanPhamBUS.Add(ToSP(d)), d => SanPhamBUS.Update(ToSP(d)), SanPhamBUS.Delete);

        var customers = new CrudPanel(new[]
        {
            new FieldDef("MaKH", "Mã KH", true, true), new FieldDef("TenKH", "Tên KH"),
            new FieldDef("DienThoai", "Điện thoại"), new FieldDef("DiemTichLuy", "Điểm tích lũy", false, true),
        }, KhachHangBUS.Search, d => KhachHangBUS.Add(ToKH(d)), d => KhachHangBUS.Update(ToKH(d)), KhachHangBUS.Delete);

        var staff = new CrudPanel(new[]
        {
            new FieldDef("MaNV", "Mã NV", true, true), new FieldDef("TenNV", "Tên NV"),
            new FieldDef("SoDienThoai", "Điện thoại"), new FieldDef("ChucVu", "Chức vụ"),
        }, NhanVienBUS.Search, d => NhanVienBUS.Add(ToNV(d)), d => NhanVienBUS.Update(ToNV(d)), NhanVienBUS.Delete);

        AddTab("Bán hàng", _sales);
        AddTab("Sản phẩm", products);
        AddTab("Khách hàng", customers);
        AddTab("Nhân viên", staff);
        AddTab("Báo cáo", _report);
        Controls.Add(_tabs);

        _tabs.SelectedIndexChanged += (s, e) =>
        {
            var c = _tabs.SelectedTab?.Controls.Count > 0 ? _tabs.SelectedTab.Controls[0] : null;
            if (c is SalesPanel sp) sp.ReloadLookups();
            else if (c is CrudPanel cp) cp.RefreshData();
            else if (c is ReportPanel rp) rp.LoadReport();
        };
    }

    void AddTab(string title, Control c)
    {
        var tp = new TabPage(title);
        c.Dock = DockStyle.Fill;
        tp.Controls.Add(c);
        _tabs.TabPages.Add(tp);
    }

    static int Id(Dictionary<string, string> d, string key) => int.TryParse(d[key], out var v) ? v : 0;

    static SanPhamDTO ToSP(Dictionary<string, string> d) => new()
    {
        MaSP = d["MaSP"].Trim(), TenSP = d["TenSP"].Trim(),
        GiaBan = Num.Dec(d["GiaBan"], "Giá bán"), SoLuongTon = Num.Int(d["SoLuongTon"], "Tồn kho")
    };

    static KhachHangDTO ToKH(Dictionary<string, string> d) => new()
    { MaKH = Id(d, "MaKH"), TenKH = d["TenKH"].Trim(), DienThoai = d["DienThoai"] };

    static NhanVienDTO ToNV(Dictionary<string, string> d) => new()
    { MaNV = Id(d, "MaNV"), TenNV = d["TenNV"].Trim(), SoDienThoai = d["SoDienThoai"], ChucVu = d["ChucVu"].Trim() };
}
