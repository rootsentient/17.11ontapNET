using HrmPayroll.BUS;
using HrmPayroll.DTO;

namespace HrmPayroll.GUI;

public class MainForm : Form
{
    readonly TabControl _tabs = new() { Dock = DockStyle.Fill };

    public MainForm()
    {
        Text = "HRM & Payroll System - HRMDB";
        Size = new Size(1150, 740);
        MinimumSize = new Size(900, 620);
        StartPosition = FormStartPosition.CenterScreen;

        var depts = new CrudPanel(new[]
        {
            new FieldDef("MaPB", "Mã PB", true, true), new FieldDef("TenPB", "Tên phòng ban"), new FieldDef("Mota", "Mô tả"),
        }, PhongBanBUS.Search, d => PhongBanBUS.Add(ToPB(d)), d => PhongBanBUS.Update(ToPB(d)), PhongBanBUS.Delete);

        var staff = new CrudPanel(new[]
        {
            new FieldDef("MaNV", "Mã NV", true, true), new FieldDef("HoTen", "Họ tên"),
            new FieldDef("NgaySinh", "Ngày sinh (dd/MM/yyyy)"), new FieldDef("CCCD", "CCCD"),
            new FieldDef("MaPB", "Phòng ban", false, false, () => PhongBanBUS.Search(""), "MaPB", "TenPB"),
            new FieldDef("LuongCoBan", "Lương cơ bản"), new FieldDef("HeSoLuong", "Hệ số lương"),
        }, NhanVienBUS.Search, d => NhanVienBUS.Add(ToNV(d)), d => NhanVienBUS.Update(ToNV(d)), NhanVienBUS.Delete);

        AddTab("Phòng ban", depts);
        AddTab("Nhân viên", staff);
        AddTab("Chấm công & Lương", new PayrollPanel());
        Controls.Add(_tabs);

        _tabs.SelectedIndexChanged += (s, e) =>
        {
            var c = _tabs.SelectedTab?.Controls.Count > 0 ? _tabs.SelectedTab.Controls[0] : null;
            if (c is CrudPanel cp) { cp.ReloadLookups(); cp.RefreshData(); }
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

    static PhongBanDTO ToPB(Dictionary<string, string> d) => new()
    { MaPB = Id(d, "MaPB"), TenPB = d["TenPB"].Trim(), Mota = d["Mota"].Trim() };

    static NhanVienDTO ToNV(Dictionary<string, string> d) => new()
    {
        MaNV = Id(d, "MaNV"),
        HoTen = d["HoTen"].Trim(),
        NgaySinh = string.IsNullOrWhiteSpace(d["NgaySinh"]) ? null : Num.Date(d["NgaySinh"], "Ngày sinh"),
        CCCD = d["CCCD"],
        MaPB = Id(d, "MaPB"),
        LuongCoBan = Num.Dec(d["LuongCoBan"], "Lương cơ bản"),
        HeSoLuong = Num.Dbl(d["HeSoLuong"], "Hệ số lương")
    };
}
