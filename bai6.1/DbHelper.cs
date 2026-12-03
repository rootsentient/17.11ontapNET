namespace RetailSalesSystem.DAL;

public static class DbHelper
{
    // SỬA Server cho khớp máy bạn: "." | localhost\SQLEXPRESS | (localdb)\MSSQLLocalDB
    public static string ConnectionString =
        @"Server=localhost\SQLEXPRESS;Database=SalesDB;Integrated Security=True;TrustServerCertificate=True;";

    public static SqlConnection Open()
    {
        var c = new SqlConnection(ConnectionString);
        c.Open();
        return c;
    }

    public static void Test() { using var c = Open(); }

    // Mọi giá trị đều đi qua SqlParameter -> chống SQL Injection
    public static SqlParameter P(string name, object value) => new SqlParameter(name, value ?? DBNull.Value);

    // Escape ký tự đại diện của LIKE rồi bọc %...%
    public static string Like(string kw) =>
        "%" + (kw ?? "").Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]") + "%";

    public static DataTable Query(string sql, params SqlParameter[] ps)
    {
        using var conn = new SqlConnection(ConnectionString);
        using var da = new SqlDataAdapter(sql, conn);
        da.SelectCommand.Parameters.AddRange(ps);
        var dt = new DataTable();
        da.Fill(dt);
        return dt;
    }

    public static int NonQuery(string sql, params SqlParameter[] ps)
    {
        using var conn = Open();
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddRange(ps);
        return cmd.ExecuteNonQuery();
    }

    public static object Scalar(string sql, params SqlParameter[] ps)
    {
        using var conn = Open();
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddRange(ps);
        return cmd.ExecuteScalar();
    }

    public static string Describe(SqlException ex) => ex.Number switch
    {
        2627 or 2601 => "Dữ liệu bị trùng (mã, số điện thoại hoặc CCCD đã tồn tại).",
        547 => "Vi phạm ràng buộc: dữ liệu đang được bảng khác tham chiếu hoặc giá trị không hợp lệ.",
        _ => "Lỗi SQL Server: " + ex.Message
    };
}
