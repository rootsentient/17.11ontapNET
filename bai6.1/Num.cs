using System.Globalization;

namespace RetailSalesSystem.BUS;

public static class Num
{
    static readonly CultureInfo[] Cultures = { CultureInfo.CurrentCulture, CultureInfo.InvariantCulture };

    public static decimal Dec(string s, string field)
    {
        s = (s ?? "").Trim();
        foreach (var c in Cultures)
            if (decimal.TryParse(s, NumberStyles.Number, c, out var v)) return v;
        throw new ArgumentException($"{field} phải là số.");
    }

    public static bool TryDbl(string s, out double v)
    {
        s = (s ?? "").Trim();
        const NumberStyles st = NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign;
        foreach (var c in Cultures)
            if (double.TryParse(s, st, c, out v)) return true;
        v = 0;
        return false;
    }

    public static double Dbl(string s, string field) =>
        TryDbl(s, out var v) ? v : throw new ArgumentException($"{field} phải là số.");

    public static int Int(string s, string field) =>
        int.TryParse((s ?? "").Trim(), NumberStyles.Integer, CultureInfo.CurrentCulture, out var v)
            ? v : throw new ArgumentException($"{field} phải là số nguyên.");

    public static DateTime Date(string s, string field) =>
        DateTime.TryParseExact((s ?? "").Trim(), new[] { "dd/MM/yyyy", "d/M/yyyy" },
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
            ? d : throw new ArgumentException($"{field} phải có dạng dd/MM/yyyy.");
}
