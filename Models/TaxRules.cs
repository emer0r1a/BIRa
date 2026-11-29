namespace BIRa.Models;

/// Rates and thresholds used by the estimator, in one place so they are easy to update.
/// These are simplified for an estimate. Always confirm against current BIR issuances.
public static class TaxRules
{
    // Income tax options for individuals
    public const decimal Flat8Rate = 0.08m;
    public const decimal Flat8Allowance = 250_000m;
    public const decimal Flat8GrossCeiling = 3_000_000m;
    public const decimal OsdRate = 0.40m;

    // Business taxes
    public const decimal PercentageTaxRate = 0.03m;
    public const decimal VatRate = 0.12m;

    /// Compromise penalty for late filing when no tax is due.
    public const decimal NoTaxDueCompromise = 1_000m;

    /// Late-filing compromise penalty by amount of tax unpaid (RMO 7-2015, Annex A, Sec. 255).
    /// Each band is "up to and including" the amount.
    public static readonly (decimal UpTo, decimal Compromise)[] CompromiseBands =
    {
        (5_000m, 1_000m),
        (10_000m, 3_000m),
        (20_000m, 5_000m),
        (50_000m, 10_000m),
        (100_000m, 15_000m),
        (500_000m, 20_000m),
        (1_000_000m, 30_000m),
        (5_000_000m, 40_000m),
        (decimal.MaxValue, 50_000m),
    };
}
