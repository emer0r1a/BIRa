namespace BIRa.Models;

/// Taxpayer size under the EOPT Act, based on annual gross sales.
public enum TaxpayerClass
{
    Micro,
    Small,
    Medium,
    Large,
}

public static class TaxpayerClassExtensions
{
    public static TaxpayerClass FromGrossSales(decimal annualGrossSales) => annualGrossSales switch
    {
        < 3_000_000m => TaxpayerClass.Micro,
        < 20_000_000m => TaxpayerClass.Small,
        < 1_000_000_000m => TaxpayerClass.Medium,
        _ => TaxpayerClass.Large,
    };

    public static string Label(this TaxpayerClass c) => c.ToString();

    public static string Range(this TaxpayerClass c) => c switch
    {
        TaxpayerClass.Micro => "Under ₱3M",
        TaxpayerClass.Small => "₱3M to under ₱20M",
        TaxpayerClass.Medium => "₱20M to under ₱1B",
        _ => "₱1B and above",
    };

    /// Micro and small taxpayers get reduced civil penalties.
    public static bool HasReducedPenalties(this TaxpayerClass c) => c is TaxpayerClass.Micro or TaxpayerClass.Small;

    public static decimal SurchargeRate(this TaxpayerClass c) => c.HasReducedPenalties() ? 0.10m : 0.25m;

    /// Yearly interest rate on unpaid tax.
    public static decimal InterestRate(this TaxpayerClass c) => c.HasReducedPenalties() ? 0.06m : 0.12m;
}
