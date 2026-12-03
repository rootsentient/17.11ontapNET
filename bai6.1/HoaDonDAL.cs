using RetailSalesSystem.DTO;
using static RetailSalesSystem.DAL.DbHelper;

namespace RetailSalesSystem.DAL;

public static class HoaDonDAL
{
    /// <summary>
    /// Lập hóa đơn trong MỘT SqlTransaction (ACID): HoaDon + ChiTietHoaDon + trừ tồn kho + cộng điểm.
    /// Bất kỳ lỗi nào (kể cả thiếu tồn kho) -> Rollback toàn bộ.
    /// </summary>
    public static int TaoHoaDon(HoaDonDTO hd)
    {
        using var conn = Open();
        using var trans = conn.BeginTransaction();
        try
        {
            // 1. Chèn HoaDon (tổng tiền cập nhật sau khi cộng xong các dòng)
            int maHD;
            using (var cmd = new SqlCommand(
                "INSERT INTO HoaDon(MaNV, MaKH, TongTien) OUTPUT INSERTED.MaHD VALUES (@nv, @kh, 0)", conn, trans))
            {
                cmd.Parameters.Add(P("@nv", hd.MaNV));
                cmd.Parameters.Add(P("@kh", hd.MaKH));
                maHD = (int)cmd.ExecuteScalar();
            }

            decimal tong = 0;
            foreach (var ct in hd.ChiTiet)
            {
                // Khóa dòng sản phẩm, lấy giá và tồn kho THẬT từ DB (không tin giá từ client)
                decimal gia; int ton;
                using (var cmd = new SqlCommand(
                    "SELECT GiaBan, SoLuongTon FROM SanPham WITH (UPDLOCK, ROWLOCK) WHERE MaSP=@ma", conn, trans))
                {
                    cmd.Parameters.Add(P("@ma", ct.MaSP));
                    using var rd = cmd.ExecuteReader();
                    if (!rd.Read()) throw new InvalidOperationException($"Sản phẩm {ct.MaSP} không tồn tại.");
                    gia = rd.GetDecimal(0);
                    ton = rd.GetInt32(1);
                }

                // 3. Thiếu tồn kho -> lỗi -> Rollback (ở catch)
                if (ton < ct.SoLuong)
                    throw new InvalidOperationException($"Không đủ tồn kho cho {ct.MaSP} (còn {ton}, cần {ct.SoLuong}).");

                // 2. Chèn chi tiết
                using (var cmd = new SqlCommand(
                    "INSERT INTO ChiTietHoaDon(MaHD, MaSP, SoLuong, DonGia) VALUES (@hd, @sp, @sl, @gia)", conn, trans))
                {
                    cmd.Parameters.Add(P("@hd", maHD)); cmd.Parameters.Add(P("@sp", ct.MaSP));
                    cmd.Parameters.Add(P("@sl", ct.SoLuong)); cmd.Parameters.Add(P("@gia", gia));
                    cmd.ExecuteNonQuery();
                }

                // 3. Trừ tồn kho
                using (var cmd = new SqlCommand(
                    "UPDATE SanPham SET SoLuongTon = SoLuongTon - @sl WHERE MaSP=@sp", conn, trans))
                {
                    cmd.Parameters.Add(P("@sl", ct.SoLuong)); cmd.Parameters.Add(P("@sp", ct.MaSP));
                    cmd.ExecuteNonQuery();
                }
                tong += gia * ct.SoLuong;
            }

            using (var cmd = new SqlCommand("UPDATE HoaDon SET TongTien=@t WHERE MaHD=@hd", conn, trans))
            {
                cmd.Parameters.Add(P("@t", tong)); cmd.Parameters.Add(P("@hd", maHD));
                cmd.ExecuteNonQuery();
            }

            // 4. Cộng điểm tích lũy: DiemTichLuy += TongTien / 100000
            int diem = 0;
            if (hd.MaKH.HasValue)
            {
                diem = (int)(tong / 100000m);
                using var cmd = new SqlCommand("UPDATE KhachHang SET DiemTichLuy = DiemTichLuy + @d WHERE MaKH=@kh", conn, trans);
                cmd.Parameters.Add(P("@d", diem)); cmd.Parameters.Add(P("@kh", hd.MaKH.Value));
                cmd.ExecuteNonQuery();
            }

            // 5. Hoàn tất
            trans.Commit();
            hd.MaHD = maHD; hd.TongTien = tong; hd.DiemCong = diem;
            return maHD;
        }
        catch
        {
            try { trans.Rollback(); } catch { /* kết nối đã hỏng: SQL Server tự rollback */ }
            throw;
        }
    }
}

public static class ReportDAL
{
    // ExecuteScalar: tổng doanh thu trong ngày
    public static decimal DoanhThuNgay(DateTime ngay) => Convert.ToDecimal(Scalar(
        "SELECT ISNULL(SUM(TongTien), 0) FROM HoaDon WHERE CAST(NgayLap AS date) = @d", P("@d", ngay.Date)));

    // ExecuteScalar: tổng doanh thu trong tháng
    public static decimal DoanhThuThang(int thang, int nam) => Convert.ToDecimal(Scalar(
        "SELECT ISNULL(SUM(TongTien), 0) FROM HoaDon WHERE MONTH(NgayLap) = @m AND YEAR(NgayLap) = @y",
        P("@m", thang), P("@y", nam)));

    // SqlDataReader: Top 5 sản phẩm bán chạy
    public static List<TopSanPhamDTO> Top5()
    {
        var list = new List<TopSanPhamDTO>();
        using var conn = Open();
        using var cmd = new SqlCommand(
            @"SELECT TOP 5 c.MaSP, s.TenSP, SUM(c.SoLuong) AS TongBan
              FROM ChiTietHoaDon c JOIN SanPham s ON s.MaSP = c.MaSP
              GROUP BY c.MaSP, s.TenSP ORDER BY TongBan DESC", conn);
        using var rd = cmd.ExecuteReader();
        while (rd.Read())
            list.Add(new TopSanPhamDTO { MaSP = rd.GetString(0), TenSP = rd.GetString(1), TongBan = rd.GetInt32(2) });
        return list;
    }
}
