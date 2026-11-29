using System.Globalization;

namespace BIRa.Models;

public static class Peso
{
    /// Whole pesos, e.g. "₱28,000".
    public static string Format(decimal amount) =>
        "₱" + Math.Round(amount, 0, MidpointRounding.AwayFromZero).ToString("N0", CultureInfo.InvariantCulture);

    /// With centavos, e.g. "₱230.14".
    public static string FormatCents(decimal amount) =>
        "₱" + Math.Round(amount, 2, MidpointRounding.AwayFromZero).ToString("N2", CultureInfo.InvariantCulture);

    /// A ratio as a percentage with one decimal, e.g. 0.047 becomes "4.7%".
    public static string Percent(decimal ratio) =>
        (ratio * 100m).ToString("0.0", CultureInfo.InvariantCulture) + "%";
}
