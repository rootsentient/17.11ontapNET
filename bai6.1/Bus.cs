using System.Text.RegularExpressions;
using RetailSalesSystem.DAL;
using RetailSalesSystem.DTO;

namespace RetailSalesSystem.BUS;

static class Check
{
    public static string PhoneOrNull(string s)
    {
        s = (s ?? "").Trim();
        if (s == "") return null;
        if (!Regex.IsMatch(s, @"^\+?\d{8,14}$")) throw new ArgumentException("Số điện thoại không hợp lệ (8-14 chữ số).");
        return s;
    }
}

public static class SanPhamBUS
{
    public static DataTable Search(string kw) => SanPhamDAL.Search(kw);
    public static List<SanPhamDTO> GetAll() => SanPhamDAL.GetAll();

    static void Validate(SanPhamDTO s)
    {
        if (string.IsNullOrWhiteSpace(s.MaSP)) throw new ArgumentException("Mã sản phẩm không được trống.");
        if (s.MaSP.Length > 20) throw new ArgumentException("Mã sản phẩm tối đa 20 ký tự.");
        if (string.IsNullOrWhiteSpace(s.TenSP)) throw new ArgumentException("Tên sản phẩm không được trống.");
        if (s.GiaBan <= 0) throw new ArgumentException("Giá bán phải lớn hơn 0.");
        if (s.SoLuongTon < 0) throw new ArgumentException("Số lượng tồn không được âm.");
    }

    public static void Add(SanPhamDTO s) { Validate(s); SanPhamDAL.Insert(s); }

    public static void Update(SanPhamDTO s)
    {
        Validate(s);
        if (SanPhamDAL.Update(s) == 0) throw new ArgumentException("Không tìm thấy sản phẩm cần sửa.");
    }

    public static void Delete(string ma)
    {
        if (SanPhamDAL.Delete(ma) == 0) throw new ArgumentException("Không tìm thấy sản phẩm cần xóa.");
    }
}

public static class KhachHangBUS
{
    public static DataTable Search(string kw) => KhachHangDAL.Search(kw);
    public static List<KhachHangDTO> GetAll() => KhachHangDAL.GetAll();

    static void Validate(KhachHangDTO k)
    {
        if (string.IsNullOrWhiteSpace(k.TenKH)) throw new ArgumentException("Tên khách hàng không được trống.");
        k.DienThoai = Check.PhoneOrNull(k.DienThoai);
    }

    public static void Add(KhachHangDTO k) { Validate(k); KhachHangDAL.Insert(k); }

    public static void Update(KhachHangDTO k)
    {
        Validate(k);
        if (KhachHangDAL.Update(k) == 0) throw new ArgumentException("Không tìm thấy khách hàng cần sửa.");
    }

    public static void Delete(string id)
    {
        if (!int.TryParse(id, out var ma)) throw new ArgumentException("Hãy chọn một dòng.");
        if (KhachHangDAL.Delete(ma) == 0) throw new ArgumentException("Không tìm thấy khách hàng cần xóa.");
    }
}

public static class NhanVienBUS
{
    public static DataTable Search(string kw) => NhanVienDAL.Search(kw);
    public static List<NhanVienDTO> GetAll() => NhanVienDAL.GetAll();

    static void Validate(NhanVienDTO n)
    {
        if (string.IsNullOrWhiteSpace(n.TenNV)) throw new ArgumentException("Tên nhân viên không được trống.");
        n.SoDienThoai = Check.PhoneOrNull(n.SoDienThoai);
        if (string.IsNullOrWhiteSpace(n.ChucVu)) n.ChucVu = null;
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

public static class HoaDonBUS
{
    public const decimal DiemMoc = 100000m;

    public static int TinhDiem(decimal tong) => (int)(tong / DiemMoc);

    public static int ThanhToan(HoaDonDTO hd)
    {
        if (hd.MaNV <= 0) throw new ArgumentException("Chưa chọn nhân viên bán hàng.");
        if (hd.ChiTiet.Count == 0) throw new ArgumentException("Giỏ hàng trống.");
        if (hd.ChiTiet.Any(c => c.SoLuong <= 0)) throw new ArgumentException("Số lượng phải lớn hơn 0.");
        if (hd.ChiTiet.GroupBy(c => c.MaSP).Any(g => g.Count() > 1)) throw new ArgumentException("Giỏ hàng có sản phẩm trùng dòng.");
        return HoaDonDAL.TaoHoaDon(hd);
    }
}

public static class ReportBUS
{
    public static decimal DoanhThuNgay(DateTime d) => ReportDAL.DoanhThuNgay(d);
    public static decimal DoanhThuThang(DateTime d) => ReportDAL.DoanhThuThang(d.Month, d.Year);
    public static List<TopSanPhamDTO> Top5() => ReportDAL.Top5();
}
