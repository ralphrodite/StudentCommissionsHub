using System.Globalization;

namespace StudentCommissionsHub.Models;

// Formats prices and day counts the same way on every page.
public static class DisplayFormat
{
    // 500 becomes "₱500", 499.50 becomes "₱499.50".
    public static string Peso(decimal amount)
    {
        var format = amount % 1 == 0 ? "N0" : "N2";
        return "₱" + amount.ToString(format, CultureInfo.InvariantCulture);
    }

    // 1 becomes "1 day", 5 becomes "5 days".
    public static string Days(int days)
    {
        return days == 1 ? "1 day" : $"{days} days";
    }
}
