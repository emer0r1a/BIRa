using BIRa.Models;

namespace BIRa.Services;

/// Pure estimate math with no UI or state, so it is easy to test and to update when rules change.
public static class TaxCalculator
{
    /// Graduated income tax on a year's taxable income (rates from 2023 onwards).
    public static decimal GraduatedTax(decimal income)
    {
        if (income <= 250_000m) return 0m;
        if (income <= 400_000m) return (income - 250_000m) * 0.15m;
        if (income <= 800_000m) return 22_500m + (income - 400_000m) * 0.20m;
        if (income <= 2_000_000m) return 102_500m + (income - 800_000m) * 0.25m;
        if (income <= 8_000_000m) return 402_500m + (income - 2_000_000m) * 0.30m;
        return 2_202_500m + (income - 8_000_000m) * 0.35m;
    }

    /// Estimates tax for one regime. Business tax is VAT for VAT-registered businesses and percentage tax otherwise,
    /// except under the 8% option, which replaces percentage tax.
    public static RegimeEstimate Estimate(string regime, decimal gross, decimal expenses, bool mixedIncome, string taxType, decimal inputVat)
    {
        gross = Math.Max(0m, gross);
        expenses = Math.Max(0m, expenses);

        if (regime == BusinessOptions.Flat8)
        {
            string? note = null;
            var eligible = true;
            if (taxType == BusinessOptions.Vat)
            {
                eligible = false;
                note = "The 8% option isn’t available to VAT-registered businesses.";
            }
            else if (gross > TaxRules.Flat8GrossCeiling)
            {
                eligible = false;
                note = "The 8% option is for gross sales and receipts of ₱3M or less.";
            }

            var allowance = mixedIncome ? 0m : TaxRules.Flat8Allowance;
            var tax = Math.Max(0m, gross - allowance) * TaxRules.Flat8Rate;
            return new RegimeEstimate(regime, eligible, note, tax, 0m, "Included. The 8% replaces percentage tax.");
        }

        var taxable = regime == BusinessOptions.GraduatedOsd
            ? gross * (1m - TaxRules.OsdRate)
            : Math.Max(0m, gross - expenses);

        var (business, label, businessNote) = BusinessTax(gross, taxType, inputVat);
        return new RegimeEstimate(regime, true, businessNote, GraduatedTax(taxable), business, label);
    }

    public static IReadOnlyList<RegimeEstimate> Compare(decimal gross, decimal expenses, bool mixedIncome, string taxType, decimal inputVat) =>
        BusinessOptions.Regimes.Select(r => Estimate(r, gross, expenses, mixedIncome, taxType, inputVat)).ToList();

    private static (decimal Amount, string Label, string? Note) BusinessTax(decimal gross, string taxType, decimal inputVat)
    {
        if (taxType == BusinessOptions.Vat)
        {
            var payable = Math.Max(0m, gross * TaxRules.VatRate - Math.Max(0m, inputVat));
            return (payable, "VAT (12% less input VAT)", null);
        }

        var note = gross > TaxRules.Flat8GrossCeiling ? "Above ₱3M, VAT registration normally applies." : null;
        return (gross * TaxRules.PercentageTaxRate, "Percentage tax (3%)", note);
    }

    /// Late-filing compromise penalty from the amount of tax unpaid.
    public static decimal CompromiseFor(decimal taxDue)
    {
        if (taxDue <= 0m) return TaxRules.NoTaxDueCompromise;
        foreach (var (upTo, amount) in TaxRules.CompromiseBands)
        {
            if (taxDue <= upTo) return amount;
        }
        return TaxRules.CompromiseBands[^1].Compromise;
    }

    /// Surcharge, interest and compromise penalty for filing or paying after the due date.
    public static PenaltyEstimate Penalty(decimal taxDue, DateOnly dueDate, DateOnly paidDate, TaxpayerClass taxpayerClass)
    {
        taxDue = Math.Max(0m, taxDue);
        var days = Math.Max(0, paidDate.DayNumber - dueDate.DayNumber);
        if (days == 0) return new PenaltyEstimate(taxDue, 0, taxpayerClass, 0m, 0m, 0m);

        var surcharge = taxDue * taxpayerClass.SurchargeRate();
        var interest = taxDue * taxpayerClass.InterestRate() * days / 365m;
        return new PenaltyEstimate(taxDue, days, taxpayerClass, surcharge, interest, CompromiseFor(taxDue));
    }
}
