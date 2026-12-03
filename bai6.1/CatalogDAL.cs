using RetailSalesSystem.DTO;
using static RetailSalesSystem.DAL.DbHelper;

namespace RetailSalesSystem.DAL;

public static class SanPhamDAL
{
    // Tìm theo tên hoặc mã vạch (MaSP) với ký tự đại diện %, truyền qua SqlParameter
    public static DataTable Search(string kw) => Query(
        "SELECT MaSP, TenSP, GiaBan, SoLuongTon FROM SanPham WHERE TenSP LIKE @kw OR MaSP LIKE @kw ORDER BY MaSP",
        P("@kw", Like(kw)));

    public static List<SanPhamDTO> GetAll() => Search("").AsEnumerable().Select(r => new SanPhamDTO
    {
        MaSP = r.Field<string>("MaSP"), TenSP = r.Field<string>("TenSP"),
        GiaBan = r.Field<decimal>("GiaBan"), SoLuongTon = r.Field<int>("SoLuongTon")
    }).ToList();

    public static int Insert(SanPhamDTO s) => NonQuery(
        "INSERT INTO SanPham(MaSP, TenSP, GiaBan, SoLuongTon) VALUES (@ma, @ten, @gia, @ton)",
        P("@ma", s.MaSP), P("@ten", s.TenSP), P("@gia", s.GiaBan), P("@ton", s.SoLuongTon));

    public static int Update(SanPhamDTO s) => NonQuery(
        "UPDATE SanPham SET TenSP=@ten, GiaBan=@gia, SoLuongTon=@ton WHERE MaSP=@ma",
        P("@ma", s.MaSP), P("@ten", s.TenSP), P("@gia", s.GiaBan), P("@ton", s.SoLuongTon));

    public static int Delete(string ma) => NonQuery("DELETE FROM SanPham WHERE MaSP=@ma", P("@ma", ma));
}

public static class KhachHangDAL
{
    public static DataTable Search(string kw) => Query(
        "SELECT MaKH, TenKH, DienThoai, DiemTichLuy FROM KhachHang WHERE TenKH LIKE @kw OR DienThoai LIKE @kw ORDER BY MaKH",
        P("@kw", Like(kw)));

    public static List<KhachHangDTO> GetAll() => Search("").AsEnumerable().Select(r => new KhachHangDTO
    {
        MaKH = r.Field<int>("MaKH"), TenKH = r.Field<string>("TenKH"),
        DienThoai = r.Field<string>("DienThoai"), DiemTichLuy = r.Field<int>("DiemTichLuy")
    }).ToList();

    public static int Insert(KhachHangDTO k) => NonQuery(
        "INSERT INTO KhachHang(TenKH, DienThoai) VALUES (@ten, @sdt)", P("@ten", k.TenKH), P("@sdt", k.DienThoai));

    public static int Update(KhachHangDTO k) => NonQuery(
        "UPDATE KhachHang SET TenKH=@ten, DienThoai=@sdt WHERE MaKH=@ma",
        P("@ma", k.MaKH), P("@ten", k.TenKH), P("@sdt", k.DienThoai));

    public static int Delete(int ma) => NonQuery("DELETE FROM KhachHang WHERE MaKH=@ma", P("@ma", ma));
}

public static class NhanVienDAL
{
    public static DataTable Search(string kw) => Query(
        "SELECT MaNV, TenNV, SoDienThoai, ChucVu FROM NhanVien WHERE TenNV LIKE @kw OR SoDienThoai LIKE @kw OR ChucVu LIKE @kw ORDER BY MaNV",
        P("@kw", Like(kw)));

    public static List<NhanVienDTO> GetAll() => Search("").AsEnumerable().Select(r => new NhanVienDTO
    {
        MaNV = r.Field<int>("MaNV"), TenNV = r.Field<string>("TenNV"),
        SoDienThoai = r.Field<string>("SoDienThoai"), ChucVu = r.Field<string>("ChucVu")
    }).ToList();

    public static int Insert(NhanVienDTO n) => NonQuery(
        "INSERT INTO NhanVien(TenNV, SoDienThoai, ChucVu) VALUES (@ten, @sdt, @cv)",
        P("@ten", n.TenNV), P("@sdt", n.SoDienThoai), P("@cv", n.ChucVu));

    public static int Update(NhanVienDTO n) => NonQuery(
        "UPDATE NhanVien SET TenNV=@ten, SoDienThoai=@sdt, ChucVu=@cv WHERE MaNV=@ma",
        P("@ma", n.MaNV), P("@ten", n.TenNV), P("@sdt", n.SoDienThoai), P("@cv", n.ChucVu));

    public static int Delete(int ma) => NonQuery("DELETE FROM NhanVien WHERE MaNV=@ma", P("@ma", ma));
}
