namespace BIRa.Models;

/// Scenario tags and suggested links for the community forum.
public static class ForumCatalog
{
    public static readonly string[] Tags =
    {
        "Freelancer",
        "Mixed income",
        "Sole proprietor",
        "Late filing",
        "COR / Books",
        "8% option",
        "VAT",
    };

    /// Where each scenario points people next.
    private static readonly Dictionary<string, (string Label, string Href)> Links = new()
    {
        ["Freelancer"] = ("Collect Form 2307", "/guides?guide=form-2307"),
        ["Mixed income"] = ("Salary plus side income", "/hub?article=salary-plus-side-income"),
        ["Sole proprietor"] = ("Register your business", "/guides?guide=register"),
        ["Late filing"] = ("Penalty calculator", "/estimator?tab=penalty"),
        ["COR / Books"] = ("Books and receipts setup", "/guides?guide=books-receipts"),
        ["8% option"] = ("Compare regimes", "/estimator"),
        ["VAT"] = ("Percentage tax or VAT", "/hub?article=percentage-or-vat"),
    };

    public static IEnumerable<(string Label, string Href)> SuggestedLinks(IEnumerable<string> tags) =>
        tags.Where(Links.ContainsKey).Select(t => Links[t]).Distinct().Take(3);

    public static string TimeAgo(DateTime posted, DateTime now)
    {
        var span = now - posted;
        if (span.TotalMinutes < 1) return "just now";
        if (span.TotalMinutes < 60) return $"{(int)span.TotalMinutes} min ago";
        if (span.TotalHours < 24) return $"{(int)span.TotalHours} h ago";
        if (span.TotalDays < 30) return $"{(int)span.TotalDays} d ago";
        return posted.ToString("MMM d");
    }
}
