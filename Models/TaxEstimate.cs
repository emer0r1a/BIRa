namespace BIRa.Models;

/// The estimated tax under one income tax regime.
public record RegimeEstimate(
    string Regime,
    bool Eligible,
    string? Note,
    decimal IncomeTax,
    decimal BusinessTax,
    string BusinessTaxLabel)
{
    public decimal Total => IncomeTax + BusinessTax;
}

/// A late-filing penalty breakdown.
public record PenaltyEstimate(
    decimal TaxDue,
    int DaysLate,
    TaxpayerClass Class,
    decimal Surcharge,
    decimal Interest,
    decimal Compromise)
{
    public bool IsLate => DaysLate > 0;
    public decimal Penalties => Surcharge + Interest + Compromise;
    public decimal Total => TaxDue + Penalties;
}
