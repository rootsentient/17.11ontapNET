using RetailSalesSystem.DAL;
using RetailSalesSystem.GUI;

namespace RetailSalesSystem;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        try { DbHelper.Test(); }
        catch (Exception ex)
        {
            MessageBox.Show("Không kết nối được SQL Server.\n\n1) Chạy SQL\\SalesDB.sql để tạo CSDL.\n2) Sửa ConnectionString trong DAL\\DbHelper.cs.\n\nChi tiết: " + ex.Message,
                "Lỗi kết nối", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        Application.Run(new MainForm());
    }
}
