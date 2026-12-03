using HrmPayroll.DTO;
using static HrmPayroll.DAL.DbHelper;

namespace HrmPayroll.DAL;

public static class PhongBanDAL
{
    public static DataTable Search(string kw) => Query(
        "SELECT MaPB, TenPB, Mota FROM PhongBan WHERE TenPB LIKE @kw ORDER BY MaPB", P("@kw", Like(kw)));

    public static int Insert(PhongBanDTO p) => NonQuery(
        "INSERT INTO PhongBan(TenPB, Mota) VALUES (@ten, @mt)", P("@ten", p.TenPB), P("@mt", p.Mota));

    public static int Update(PhongBanDTO p) => NonQuery(
        "UPDATE PhongBan SET TenPB=@ten, Mota=@mt WHERE MaPB=@ma", P("@ma", p.MaPB), P("@ten", p.TenPB), P("@mt", p.Mota));

    public static int Delete(int ma) => NonQuery("DELETE FROM PhongBan WHERE MaPB=@ma", P("@ma", ma));
}

public static class NhanVienDAL
{
    // Tìm theo tên, phòng ban hoặc CCCD (parameterized)
    public static DataTable Search(string kw) => Query(
        @"SELECT n.MaNV, n.HoTen, n.NgaySinh, n.CCCD, n.MaPB, p.TenPB AS [Phòng ban], n.LuongCoBan, n.HeSoLuong
          FROM NhanVien n JOIN PhongBan p ON p.MaPB = n.MaPB
          WHERE n.HoTen LIKE @kw OR p.TenPB LIKE @kw OR n.CCCD LIKE @kw
          ORDER BY n.MaNV", P("@kw", Like(kw)));

    public static int Insert(NhanVienDTO n) => NonQuery(
        @"INSERT INTO NhanVien(HoTen, NgaySinh, CCCD, MaPB, LuongCoBan, HeSoLuong)
          VALUES (@ten, @ns, @cccd, @pb, @luong, @hs)",
        P("@ten", n.HoTen), P("@ns", n.NgaySinh), P("@cccd", n.CCCD), P("@pb", n.MaPB),
        P("@luong", n.LuongCoBan), P("@hs", n.HeSoLuong));

    // Cập nhật cả MaPB => chuyển phòng ban
    public static int Update(NhanVienDTO n) => NonQuery(
        @"UPDATE NhanVien SET HoTen=@ten, NgaySinh=@ns, CCCD=@cccd, MaPB=@pb, LuongCoBan=@luong, HeSoLuong=@hs
          WHERE MaNV=@ma",
        P("@ma", n.MaNV), P("@ten", n.HoTen), P("@ns", n.NgaySinh), P("@cccd", n.CCCD), P("@pb", n.MaPB),
        P("@luong", n.LuongCoBan), P("@hs", n.HeSoLuong));

    public static int Delete(int ma) => NonQuery("DELETE FROM NhanVien WHERE MaNV=@ma", P("@ma", ma));
}

/// <summary>Mô hình ngắt kết nối: DataSet + SqlDataAdapter + SqlCommandBuilder.</summary>
public class ChamCongDAL
{
    SqlDataAdapter _da;
    SqlCommandBuilder _cb;
    DataSet _ds;

    public DataTable Load(string thangNam)
    {
        _ds = new DataSet();
        _da = new SqlDataAdapter(
            "SELECT MaCong, MaNV, ThangNam, SoNgayCong, SoGioOT FROM BangChamCong WHERE ThangNam = @t",
            ConnectionString);
        _da.SelectCommand.Parameters.AddWithValue("@t", thangNam);
        // Builder tự sinh Insert/Update/Delete; chỉ so sánh khóa chính (tránh lỗi so sánh số thực)
        _cb = new SqlCommandBuilder(_da) { ConflictOption = ConflictOption.OverwriteChanges };

        var cc = new DataTable("ChamCong");
        _da.FillSchema(cc, SchemaType.Source);
        // Dòng mới tạo tạm ở client dùng id âm để không trùng khóa
        cc.Columns["MaCong"].AutoIncrementSeed = -1;
        cc.Columns["MaCong"].AutoIncrementStep = -1;
        _da.Fill(cc);
        _ds.Tables.Add(cc);

        var nv = new DataTable("NhanVien");
        new SqlDataAdapter("SELECT MaNV, HoTen FROM NhanVien ORDER BY MaNV", ConnectionString).Fill(nv);
        _ds.Tables.Add(nv);

        // Nhân viên chưa có dòng chấm công của tháng -> thêm dòng mới (RowState = Added)
        var have = cc.AsEnumerable().Select(r => r.Field<int>("MaNV")).ToHashSet();
        foreach (DataRow r in nv.Rows)
        {
            int ma = (int)r["MaNV"];
            if (have.Contains(ma)) continue;
            var nr = cc.NewRow();
            nr["MaNV"] = ma; nr["ThangNam"] = thangNam; nr["SoNgayCong"] = 0.0; nr["SoGioOT"] = 0.0;
            cc.Rows.Add(nr);
        }

        // Cột hiển thị họ tên lấy từ bảng cha qua DataRelation (không thuộc câu SELECT)
        _ds.Relations.Add("FK_NV", nv.Columns["MaNV"], cc.Columns["MaNV"], false);
        cc.Columns.Add("HoTen", typeof(string), "Parent(FK_NV).HoTen");
        return cc;
    }

    /// <summary>Đồng bộ mọi thay đổi (thêm/sửa) về SQL Server trong một lần gọi.</summary>
    public int Save() => _da.Update(_ds.Tables["ChamCong"]);
}

public static class LuongDAL
{
    public static bool IsLocked(string t) => (int)Scalar(
        "SELECT COUNT(*) FROM BangChamCong WHERE ThangNam=@t AND DaChot=1", P("@t", t)) > 0;

    public static DataTable DuLieuTinhLuong(string t) => Query(
        @"SELECT c.MaNV, n.HoTen, n.LuongCoBan, n.HeSoLuong, c.SoNgayCong, c.SoGioOT
          FROM BangChamCong c JOIN NhanVien n ON n.MaNV = c.MaNV
          WHERE c.ThangNam=@t ORDER BY c.MaNV", P("@t", t));

    public static DataTable BangLuong(string t) => Query(
        @"SELECT l.MaNV, n.HoTen, l.ThangNam, l.ThucLinh
          FROM BangLuong l JOIN NhanVien n ON n.MaNV = l.MaNV
          WHERE l.ThangNam=@t ORDER BY l.MaNV", P("@t", t));

    /// <summary>Chốt lương trong 1 SqlTransaction: ghi BangLuong cho toàn bộ NV của tháng + khóa chấm công.</summary>
    public static int ChotLuong(string t, Func<decimal, double, double, double, decimal> tinh)
    {
        using var conn = Open();
        using var trans = conn.BeginTransaction();
        try
        {
            // Khóa các dòng chấm công của tháng và đọc dữ liệu trong cùng giao dịch
            var dt = new DataTable();
            using (var cmd = new SqlCommand(
                @"SELECT c.MaNV, n.LuongCoBan, n.HeSoLuong, c.SoNgayCong, c.SoGioOT, c.DaChot
                  FROM BangChamCong c WITH (UPDLOCK, HOLDLOCK) JOIN NhanVien n ON n.MaNV = c.MaNV
                  WHERE c.ThangNam=@t", conn, trans))
            {
                cmd.Parameters.Add(P("@t", t));
                new SqlDataAdapter(cmd).Fill(dt);
            }
            if (dt.Rows.Count == 0) throw new InvalidOperationException($"Tháng {t} chưa có dữ liệu chấm công.");
            if (dt.AsEnumerable().Any(r => r.Field<bool>("DaChot")))
                throw new InvalidOperationException($"Tháng {t} đã được chốt lương trước đó.");

            foreach (DataRow r in dt.Rows)
            {
                decimal luong = tinh((decimal)r["LuongCoBan"], (double)r["HeSoLuong"], (double)r["SoNgayCong"], (double)r["SoGioOT"]);
                using var cmd = new SqlCommand(
                    "INSERT INTO BangLuong(MaNV, ThangNam, ThucLinh) VALUES (@nv, @t, @tl)", conn, trans);
                cmd.Parameters.Add(P("@nv", r["MaNV"]));
                cmd.Parameters.Add(P("@t", t));
                cmd.Parameters.Add(P("@tl", luong));
                cmd.ExecuteNonQuery();
            }

            using (var cmd = new SqlCommand("UPDATE BangChamCong SET DaChot = 1 WHERE ThangNam=@t", conn, trans))
            {
                cmd.Parameters.Add(P("@t", t));
                cmd.ExecuteNonQuery();
            }
            trans.Commit();
            return dt.Rows.Count;
        }
        catch
        {
            try { trans.Rollback(); } catch { }
            throw;
        }
    }
}
