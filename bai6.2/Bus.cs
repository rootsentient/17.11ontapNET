using System.Text.RegularExpressions;
using HrmPayroll.DAL;
using HrmPayroll.DTO;

namespace HrmPayroll.BUS;

public static class PhongBanBUS
{
    public static DataTable Search(string kw) => PhongBanDAL.Search(kw);

    static void Validate(PhongBanDTO p)
    {
        if (string.IsNullOrWhiteSpace(p.TenPB)) throw new ArgumentException("Tên phòng ban không được trống.");
        if (string.IsNullOrWhiteSpace(p.Mota)) p.Mota = null;
    }

    public static void Add(PhongBanDTO p) { Validate(p); PhongBanDAL.Insert(p); }

    public static void Update(PhongBanDTO p)
    {
        Validate(p);
        if (PhongBanDAL.Update(p) == 0) throw new ArgumentException("Không tìm thấy phòng ban cần sửa.");
    }

    public static void Delete(string id)
    {
        if (!int.TryParse(id, out var ma)) throw new ArgumentException("Hãy chọn một dòng.");
        if (PhongBanDAL.Delete(ma) == 0) throw new ArgumentException("Không tìm thấy phòng ban cần xóa.");
    }
}

public static class NhanVienBUS
{
    public static DataTable Search(string kw) => NhanVienDAL.Search(kw);

    static void Validate(NhanVienDTO n)
    {
        if (string.IsNullOrWhiteSpace(n.HoTen)) throw new ArgumentException("Họ tên không được trống.");
        if (n.MaPB <= 0) throw new ArgumentException("Hãy chọn phòng ban.");
        n.CCCD = string.IsNullOrWhiteSpace(n.CCCD) ? null : n.CCCD.Trim();
        if (n.CCCD != null && !Regex.IsMatch(n.CCCD, @"^(\d{9}|\d{12})$")) throw new ArgumentException("CCCD phải gồm 9 hoặc 12 chữ số.");
        if (n.NgaySinh.HasValue && (n.NgaySinh > DateTime.Today || n.NgaySinh < new DateTime(1900, 1, 1)))
            throw new ArgumentException("Ngày sinh không hợp lệ.");
        if (n.LuongCoBan <= 0) throw new ArgumentException("Lương cơ bản phải lớn hơn 0.");
        if (n.HeSoLuong <= 0) throw new ArgumentException("Hệ số lương phải lớn hơn 0.");
    }

    public static void Add(NhanVienDTO n) { Validate(n); NhanVienDAL.Insert(n); }

    public static void Update(NhanVienDTO n)
    {
        Validate(n);
        if (NhanVienDAL.Update(n) == 0) throw new ArgumentException("Không tìm thấy nhân viên cần sửa.");
    }

    public static void Delete(string id)
    {
        if (!int.TryParse(id, out var ma)) throw new ArgumentException("Hãy chọn một dòng.");
        if (NhanVienDAL.Delete(ma) == 0) throw new ArgumentException("Không tìm thấy nhân viên cần xóa.");
    }
}

public class ChamCongBUS
{
    readonly ChamCongDAL _dal = new();

    public static string ThangNam(int thang, int nam) => $"{thang:00}/{nam}";
    public bool IsLocked(string t) => LuongDAL.IsLocked(t);
    public DataTable Load(string t) => _dal.Load(t);

    public int Save(string t, DataTable dt)
    {
        if (IsLocked(t)) throw new InvalidOperationException($"Tháng {t} đã chốt lương, không thể sửa chấm công.");
        var changed = dt.GetChanges();
        if (changed == null) return 0;
        foreach (DataRow r in changed.Rows)
        {
            if (r.RowState == DataRowState.Deleted) continue;
            string ten = r["HoTen"] as string ?? r["MaNV"].ToString();
            if (r["SoNgayCong"] is DBNull) throw new ArgumentException($"{ten}: số ngày công không được trống.");
            if (r["SoGioOT"] is DBNull) throw new ArgumentException($"{ten}: số giờ OT không được trống.");
            double ngay = (double)r["SoNgayCong"], ot = (double)r["SoGioOT"];
            if (ngay < 0 || ngay > 31) throw new ArgumentException($"{ten}: số ngày công phải trong khoảng 0-31.");
            if (ot < 0) throw new ArgumentException($"{ten}: số giờ OT không được âm.");
        }
        return _dal.Save();
    }
}

public static class LuongBUS
{
    public const decimal NgayChuan = 22m;
    public const decimal DonGiaOT = 50000m;

    // ThucLinh = (LuongCoBan * HeSoLuong / 22) * SoNgayCong + SoGioOT * 50,000
    public static decimal TinhLuong(decimal luongCB, double heSo, double ngayCong, double gioOT) =>
        Math.Round(luongCB * (decimal)heSo / NgayChuan * (decimal)ngayCong + (decimal)gioOT * DonGiaOT, 0, MidpointRounding.AwayFromZero);

    public static DataTable Preview(string t)
    {
        var dt = LuongDAL.DuLieuTinhLuong(t);
        dt.Columns.Add("ThucLinh", typeof(decimal));
        foreach (DataRow r in dt.Rows)
            r["ThucLinh"] = TinhLuong((decimal)r["LuongCoBan"], (double)r["HeSoLuong"], (double)r["SoNgayCong"], (double)r["SoGioOT"]);
        return dt;
    }

    public static DataTable BangLuong(string t) => LuongDAL.BangLuong(t);

    public static int Chot(string t) => LuongDAL.ChotLuong(t, TinhLuong);
}
