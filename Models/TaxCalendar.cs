namespace BIRa.Models;

/// <summary>
/// Generates real Philippine BIR statutory due dates for a given business.
/// All dates are adjusted forward through weekends and fixed-date holidays by PhCalendar.
/// Movable holidays and BIR advisories are NOT included — always confirm with the BIR.
/// </summary>
public static class TaxCalendar
{
    /// <summary>
    /// Generates upcoming deadlines for <paramref name="business"/> starting from <paramref name="today"/>,
    /// covering the remainder of the current year and the next few quarters into next year.
    /// Respects <see cref="Business.RegisteredOn"/> so periods that ended prior to registration are omitted.
    /// </summary>
    public static List<Deadline> GetUpcomingDeadlines(Business business, DateOnly today, int firstId = 0)
    {
        var id = firstId;
        var years = new[] { today.Year, today.Year + 1 };
        var all = new List<(DateOnly PeriodEnd, Deadline Item)>();

        foreach (var y in years)
        {
            all.AddRange(IncomeQuarterly(business, y, ref id));
            all.Add((new DateOnly(y, 12, 31), AnnualIncome(business, y, ref id)));

            switch (business.TaxType)
            {
                case BusinessOptions.PercentageTax:
                    all.AddRange(PercentageTaxQuarterly(business, y, ref id));
                    break;
                case BusinessOptions.Vat:
                    all.AddRange(VatQuarterly(business, y, ref id));
                    break;
            }
        }

        // Keep deadlines that are due today or later, within ~15 months (next 4+ quarters + annual),
        // and whose tax period didn't already end before the business registered.
        var cutoff = today.AddMonths(15);
        var reg = business.RegisteredOn;

        return all
            .Where(x => x.Item.DueDate >= today && x.Item.DueDate <= cutoff)
            .Where(x => reg is null || x.PeriodEnd >= reg.Value)
            .OrderBy(x => x.Item.DueDate)
            .Select(x => x.Item)
            .ToList();
    }

    /// <summary>
    /// Returns all statutory deadlines for <paramref name="business"/> in a single tax year.
    /// </summary>
    public static List<Deadline> GetDeadlines(Business business, int year, int firstId = 0)
    {
        var id = firstId;
        var list = new List<Deadline>();
        list.AddRange(IncomeQuarterly(business, year, ref id).Select(x => x.Item));
        list.Add(AnnualIncome(business, year, ref id));

        switch (business.TaxType)
        {
            case BusinessOptions.PercentageTax:
                list.AddRange(PercentageTaxQuarterly(business, year, ref id).Select(x => x.Item));
                break;
            case BusinessOptions.Vat:
                list.AddRange(VatQuarterly(business, year, ref id).Select(x => x.Item));
                break;
        }

        return list.OrderBy(d => d.DueDate).ToList();
    }

    /// <summary>
    /// Generates upcoming business-tax deadlines (2551Q or 2550Q) when a business's TaxType is set or changed.
    /// </summary>
    public static List<Deadline> GetUpcomingBusinessTaxDeadlines(Business business, DateOnly today, int firstId = 0)
    {
        if (business.TaxType is not (BusinessOptions.PercentageTax or BusinessOptions.Vat))
            return new List<Deadline>();

        var id = firstId;
        var years = new[] { today.Year, today.Year + 1 };
        var items = new List<(DateOnly PeriodEnd, Deadline Item)>();

        foreach (var y in years)
        {
            if (business.TaxType == BusinessOptions.PercentageTax)
                items.AddRange(PercentageTaxQuarterly(business, y, ref id));
            else if (business.TaxType == BusinessOptions.Vat)
                items.AddRange(VatQuarterly(business, y, ref id));
        }

        var cutoff = today.AddMonths(15);
        var reg = business.RegisteredOn;

        return items
            .Where(x => x.Item.DueDate >= today && x.Item.DueDate <= cutoff)
            .Where(x => reg is null || x.PeriodEnd >= reg.Value)
            .OrderBy(x => x.Item.DueDate)
            .Select(x => x.Item)
            .ToList();
    }

    // ---------------------------------------------------------------- 1701Q – quarterly income tax

    private static IEnumerable<(DateOnly PeriodEnd, Deadline Item)> IncomeQuarterly(Business business, int year, ref int id)
    {
        var reqs = Requirements["1701Q"];
        return new[]
        {
            (new DateOnly(year, 3, 31), MakeDeadline(ref id, business, "1701Q", "Quarterly income tax return",
                $"Q1 {year} (Jan–Mar)", new DateOnly(year, 5, 15), reqs)),
            (new DateOnly(year, 6, 30), MakeDeadline(ref id, business, "1701Q", "Quarterly income tax return",
                $"Q2 {year} (Apr–Jun)", new DateOnly(year, 8, 15), reqs)),
            (new DateOnly(year, 9, 30), MakeDeadline(ref id, business, "1701Q", "Quarterly income tax return",
                $"Q3 {year} (Jul–Sep)", new DateOnly(year, 11, 15), reqs)),
        };
    }

    // ---------------------------------------------------------------- 1701A – annual income tax

    private static Deadline AnnualIncome(Business business, int year, ref int id) =>
        MakeDeadline(ref id, business, "1701A", "Annual income tax return",
            $"Full year {year}",
            new DateOnly(year + 1, 4, 15),
            Requirements["1701A"]);

    // ---------------------------------------------------------------- 2551Q – percentage tax

    private static IEnumerable<(DateOnly PeriodEnd, Deadline Item)> PercentageTaxQuarterly(Business business, int year, ref int id)
    {
        var reqs = Requirements["2551Q"];
        return new[]
        {
            (new DateOnly(year, 3, 31),  MakeDeadline(ref id, business, "2551Q", "Percentage tax return",
                $"Q1 {year} (Jan–Mar)", new DateOnly(year, 4, 25), reqs)),
            (new DateOnly(year, 6, 30),  MakeDeadline(ref id, business, "2551Q", "Percentage tax return",
                $"Q2 {year} (Apr–Jun)", new DateOnly(year, 7, 25), reqs)),
            (new DateOnly(year, 9, 30),  MakeDeadline(ref id, business, "2551Q", "Percentage tax return",
                $"Q3 {year} (Jul–Sep)", new DateOnly(year, 10, 25), reqs)),
            (new DateOnly(year, 12, 31), MakeDeadline(ref id, business, "2551Q", "Percentage tax return",
                $"Q4 {year} (Oct–Dec)", new DateOnly(year + 1, 1, 25), reqs)),
        };
    }

    // ---------------------------------------------------------------- 2550Q – VAT

    private static IEnumerable<(DateOnly PeriodEnd, Deadline Item)> VatQuarterly(Business business, int year, ref int id)
    {
        var reqs = Requirements["2550Q"];
        return new[]
        {
            (new DateOnly(year, 3, 31),  MakeDeadline(ref id, business, "2550Q", "Quarterly VAT return",
                $"Q1 {year} (Jan–Mar)", new DateOnly(year, 4, 25), reqs)),
            (new DateOnly(year, 6, 30),  MakeDeadline(ref id, business, "2550Q", "Quarterly VAT return",
                $"Q2 {year} (Apr–Jun)", new DateOnly(year, 7, 25), reqs)),
            (new DateOnly(year, 9, 30),  MakeDeadline(ref id, business, "2550Q", "Quarterly VAT return",
                $"Q3 {year} (Jul–Sep)", new DateOnly(year, 10, 25), reqs)),
            (new DateOnly(year, 12, 31), MakeDeadline(ref id, business, "2550Q", "Quarterly VAT return",
                $"Q4 {year} (Oct–Dec)", new DateOnly(year + 1, 1, 25), reqs)),
        };
    }

    // ---------------------------------------------------------------- helpers

    private static Deadline MakeDeadline(ref int id, Business business,
        string code, string title, string period,
        DateOnly statutory, List<string> requirements)
    {
        var (due, note) = PhCalendar.AdjustToWorkingDay(statutory);
        return new Deadline
        {
            Id = id++,
            BusinessId = business.Id,
            FormCode = code,
            Title = title,
            Period = period,
            DueDate = due,
            AdjustmentNote = note,
            Requirements = requirements.ToList(),
        };
    }

    private static readonly Dictionary<string, List<string>> Requirements = new()
    {
        ["1701Q"] = new()
        {
            "Total gross receipts or sales for the quarter",
            "Form 2307 certificates from your clients",
            "Your Certificate of Registration (Form 2303)",
            "Payments you already made this year",
        },
        ["1701A"] = new()
        {
            "Summary of receipts and expenses for the year",
            "All Form 2307 certificates for the year",
            "Your quarterly returns and payment proofs",
            "Books of accounts or a summary sheet",
        },
        ["2551Q"] = new()
        {
            "Gross receipts for the quarter",
            "Official receipts or invoices issued",
            "Your Certificate of Registration (Form 2303)",
        },
        ["2550Q"] = new()
        {
            "Summary of sales for the quarter",
            "Invoices for your input VAT",
            "Last quarter’s return and any carried-over credits",
        },
    };
}
