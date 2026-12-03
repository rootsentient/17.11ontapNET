using RetailSalesSystem.BUS;
using RetailSalesSystem.DAL;

namespace RetailSalesSystem.GUI;

public class ReportPanel : UserControl
{
    readonly DateTimePicker dtp = new() { Format = DateTimePickerFormat.Short, Width = 130 };
    readonly Label lblNgay = new() { AutoSize = true, Margin = new Padding(3, 8, 20, 0) };
    readonly Label lblThang = new() { AutoSize = true, Margin = new Padding(3, 8, 20, 0) };
    readonly DataGridView grid = new();

    public ReportPanel()
    {
        Dock = DockStyle.Fill;
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(8) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var top = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
        var btn = new Button { Text = "Xem báo cáo", AutoSize = true, MinimumSize = new Size(110, 30) };
        btn.Click += (s, e) => LoadReport();
        top.Controls.AddRange(new Control[] { new Label { Text = "Ngày:", AutoSize = true, Margin = new Padding(3, 8, 3, 0) }, dtp, btn });

        var sums = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
        sums.Controls.AddRange(new Control[] { lblNgay, lblThang });

        grid.Dock = DockStyle.Fill;
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.RowHeadersVisible = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.BackgroundColor = SystemColors.Window;

        root.Controls.Add(top, 0, 0);
        root.Controls.Add(sums, 0, 1);
        root.Controls.Add(grid, 0, 2);
        Controls.Add(root);
        LoadReport();
    }

    public void LoadReport()
    {
        try
        {
            lblNgay.Text = $"Doanh thu ngày {dtp.Value:dd/MM/yyyy}: {ReportBUS.DoanhThuNgay(dtp.Value):N0} đ";
            lblThang.Text = $"Doanh thu tháng {dtp.Value:MM/yyyy}: {ReportBUS.DoanhThuThang(dtp.Value):N0} đ";
            grid.DataSource = null;
            grid.DataSource = ReportBUS.Top5();
            if (grid.Columns["MaSP"] != null) grid.Columns["MaSP"].HeaderText = "Mã SP";
            if (grid.Columns["TenSP"] != null) grid.Columns["TenSP"].HeaderText = "Top 5 bán chạy - Tên SP";
            if (grid.Columns["TongBan"] != null) grid.Columns["TongBan"].HeaderText = "Tổng SL đã bán";
        }
        catch (SqlException ex) { MessageBox.Show(DbHelper.Describe(ex)); }
    }
}
