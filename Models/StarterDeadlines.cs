namespace BIRa.Models;

/// Builds the starting set of deadlines for a newly added business, from its tax type.
/// Dates are relative to today and moved to working days. Replace with real due dates when available.
public static class StarterDeadlines
{
    private static readonly Dictionary<string, string[]> Requirements = new()
    {
        ["1701Q"] = new[] { "Total gross receipts or sales for the quarter", "Form 2307 certificates from your clients", "Your Certificate of Registration (Form 2303)", "Payments you already made this year" },
        ["1701A"] = new[] { "Summary of receipts and expenses for the year", "All Form 2307 certificates for the year", "Your quarterly returns and payment proofs", "Books of accounts or a summary sheet" },
        ["2551Q"] = new[] { "Gross receipts for the quarter", "Official receipts or invoices issued", "Your Certificate of Registration (Form 2303)" },
        ["2550Q"] = new[] { "Summary of sales for the quarter", "Invoices for your input VAT", "Last quarter’s return and any carried-over credits" },
    };

    /// <summary>Avatar colours handed out to businesses the user adds. Amber and red stay reserved for alerts.</summary>
    public static readonly string[] AvatarPalette =
    {
        "bg-[#ADEE68] text-[#001F3E]",
        "bg-[#1FBCCF] text-[#001F3E]",
        "bg-[#DCEBFA] text-[#0A4F99]",
        "bg-[#0F69C5] text-white",
    };

    private static Deadline Build(int id, int businessId, string code, string title, string period, int dayOffset, DateOnly today, bool filed = false)
    {
        var (due, note) = PhCalendar.AdjustToWorkingDay(today.AddDays(dayOffset));
        return new Deadline
        {
            Id = id,
            BusinessId = businessId,
            FormCode = code,
            Title = title,
            Period = period,
            DueDate = due,
            AdjustmentNote = note,
            IsFiled = filed,
            FiledOn = filed ? due.AddDays(-2) : null,
            Requirements = Requirements[code].ToList(),
        };
    }

    /// <summary>The percentage tax or VAT return that matches a business's tax type, if it has one.</summary>
    public static Deadline? CreateBusinessTaxDeadline(Business business, DateOnly today, int id) => business.TaxType switch
    {
        BusinessOptions.PercentageTax => Build(id, business.Id, "2551Q", "Percentage tax return", "Next quarter", 49, today),
        BusinessOptions.Vat => Build(id, business.Id, "2550Q", "Quarterly VAT return", "Next quarter", 49, today),
        _ => null,
    };

    /// <summary>A starting set of deadlines for a newly added business.</summary>
    public static List<Deadline> CreateStarterDeadlines(Business business, DateOnly today, int firstId)
    {
        var id = firstId;
        var list = new List<Deadline>
        {
            Build(id++, business.Id, "1701Q", "Quarterly income tax return", "Next quarter", 34, today),
            Build(id++, business.Id, "1701A", "Annual income tax return", "2026", 140, today),
        };

        var tax = CreateBusinessTaxDeadline(business, today, id);
        if (tax is not null) list.Add(tax);

        return list;
    }
}
