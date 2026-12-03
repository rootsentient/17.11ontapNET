namespace RetailSalesSystem.DTO;

public class NhanVienDTO
{
    public int MaNV { get; set; }
    public string TenNV { get; set; } = "";
    public string SoDienThoai { get; set; }
    public string ChucVu { get; set; }
    public string Display => string.IsNullOrEmpty(ChucVu) ? TenNV : $"{TenNV} ({ChucVu})";
}

public class KhachHangDTO
{
    public int MaKH { get; set; }
    public string TenKH { get; set; } = "";
    public string DienThoai { get; set; }
    public int DiemTichLuy { get; set; }
    public string Display => MaKH == 0 ? "Khách lẻ" : $"{TenKH} ({DienThoai}) - {DiemTichLuy} điểm";
}

public class SanPhamDTO
{
    public string MaSP { get; set; } = "";
    public string TenSP { get; set; } = "";
    public decimal GiaBan { get; set; }
    public int SoLuongTon { get; set; }
    public string Display => $"{MaSP} - {TenSP} ({GiaBan:N0}đ, tồn {SoLuongTon})";
}

public class ChiTietHoaDonDTO
{
    public string MaSP { get; set; } = "";
    public string TenSP { get; set; } = "";
    public int SoLuong { get; set; }
    public decimal DonGia { get; set; }
    public decimal ThanhTien => SoLuong * DonGia;
}

public class HoaDonDTO
{
    public int MaHD { get; set; }
    public DateTime NgayLap { get; set; }
    public int MaNV { get; set; }
    public int? MaKH { get; set; }
    public decimal TongTien { get; set; }
    public int DiemCong { get; set; }
    public List<ChiTietHoaDonDTO> ChiTiet { get; set; } = new();
}

public class TopSanPhamDTO
{
    public string MaSP { get; set; } = "";
    public string TenSP { get; set; } = "";
    public int TongBan { get; set; }
}
