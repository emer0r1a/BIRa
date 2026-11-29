namespace BIRa.Models;

/// <summary>
/// Builds the starting set of deadlines for a newly added business.
/// Uses TaxCalendar to generate real statutory due dates adjusted for weekends and holidays.
/// </summary>
public static class StarterDeadlines
{
    /// <summary>Avatar colours handed out to businesses the user adds. Amber and red stay reserved for alerts.</summary>
    public static readonly string[] AvatarPalette =
    {
        "bg-[#ADEE68] text-[#001F3E]",
        "bg-[#1FBCCF] text-[#001F3E]",
        "bg-[#DCEBFA] text-[#0A4F99]",
        "bg-[#0F69C5] text-white",
    };

    /// <summary>
    /// Generates upcoming statutory deadlines for the business (current and upcoming quarters).
    /// </summary>
    public static List<Deadline> CreateStarterDeadlines(Business business, DateOnly today, int firstId) =>
        TaxCalendar.GetUpcomingDeadlines(business, today, firstId);

    /// <summary>
    /// Generates upcoming percentage tax or VAT returns when a business's tax type is added or changed.
    /// </summary>
    public static List<Deadline> CreateBusinessTaxDeadlines(Business business, DateOnly today, int firstId) =>
        TaxCalendar.GetUpcomingBusinessTaxDeadlines(business, today, firstId);
}
