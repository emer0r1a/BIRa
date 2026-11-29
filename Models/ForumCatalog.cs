namespace BIRa.Models;

/// Scenario tags, suggested links and sample threads for the community forum.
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

    /// Sample threads, dated relative to now so the list always looks current.
    public static List<ForumThread> CreateSample(DateTime now)
    {
        DateTime Ago(double hours) => now.AddHours(-hours);

        return new List<ForumThread>
        {
            new()
            {
                Id = 1, Title = "I have a day job and freelance work. Which form do I file?", Author = "Andrea L.", Posted = Ago(5), Votes = 24,
                Tags = new[] { "Freelancer", "Mixed income" }, Context = "Graduated + OSD · Percentage Tax",
                Body = "I’m employed full time and started taking design clients on the side this year. My employer withholds tax on my salary. Do I need to file anything for the freelance income, and which forms?",
                Replies = new()
                {
                    new() { Id = 1, Author = "BIRa helper", Role = "Helper", Posted = Ago(4), IsVerified = true,
                            Body = "Your salary is handled by your employer’s withholding, but your side income is separate. Mixed-income earners generally file the quarterly return (1701Q) and an annual return (1701), reporting both kinds of income on the annual one. Check your COR for the exact forms you’re registered to file." },
                    new() { Id = 2, Author = "Tomas P.", Posted = Ago(3), Body = "Same here. I also had to tell my RDO that I have both kinds of income when I registered." },
                },
            },
            new()
            {
                Id = 2, Title = "Missed my 1701Q by two weeks with no income. What now?", Author = "Carla B.", Posted = Ago(20), Votes = 17,
                Tags = new[] { "Late filing", "Freelancer" }, Context = "8% flat income tax · Income tax only",
                Body = "I forgot to file my quarterly return and I had no clients that quarter, so no tax to pay. Is there still a penalty? Should I just file now?",
                Replies = new()
                {
                    new() { Id = 1, Author = "Jun R.", Posted = Ago(18), IsAccepted = true,
                            Body = "File as soon as you can. With no tax due there’s nothing for surcharge or interest to apply to, but a compromise penalty can still apply for filing late. Try the penalty calculator with 0 as the tax due to see the amount." },
                    new() { Id = 2, Author = "Carla B.", Posted = Ago(16), Body = "Thanks, that’s what I needed. Filed this morning." },
                },
            },
            new()
            {
                Id = 3, Title = "My COR lists two tax types. Do I really need both?", Author = "Mica S.", Posted = Ago(30), Votes = 9,
                Tags = new[] { "COR / Books", "Sole proprietor" }, Context = "Graduated + itemized · VAT",
                Body = "My Certificate of Registration shows both income tax and percentage tax, but I think my sales are small. Do I have to file for both, or can I drop one?",
                Replies = new()
                {
                    new() { Id = 1, Author = "Noel D.", Posted = Ago(26), Body = "Your COR lists what you’re registered to file, so I’d keep filing both until the BIR updates it. You can ask your RDO about changing the registration." },
                },
            },
            new()
            {
                Id = 4, Title = "Can I switch from the 8% option to graduated rates mid-year?", Author = "Ria G.", Posted = Ago(52), Votes = 12,
                Tags = new[] { "8% option", "Freelancer" }, Context = "8% flat income tax · Income tax only",
                Body = "I chose the 8% option in my first quarterly return, but my expenses turned out much higher than I expected. Can I change to graduated rates with itemized deductions now?",
                Replies = new()
                {
                    new() { Id = 1, Author = "Andrea L.", Posted = Ago(48), Body = "From what I read, the choice is made on your first quarterly return and generally holds for the whole year. You can usually pick again for the next year. Please confirm with your RDO." },
                },
            },
            new()
            {
                Id = 5, Title = "Percentage tax or VAT? My sales passed ₱3M this year", Author = "Noel D.", Posted = Ago(75), Votes = 15,
                Tags = new[] { "VAT", "Sole proprietor" }, Context = "Graduated + OSD · Percentage Tax",
                Body = "My yearly sales just went over ₱3 million. I’ve been filing percentage tax. Do I need to switch to VAT now, and when?",
                Replies = new()
                {
                    new() { Id = 1, Author = "BIRa helper", Role = "Helper", Posted = Ago(70), IsVerified = true,
                            Body = "Once your gross sales or receipts go above ₱3 million, VAT registration generally applies, and percentage tax no longer does. Talk to your RDO about registering and the effective date, and keep your invoices ready for input VAT." },
                },
            },
            new()
            {
                Id = 6, Title = "Do I need to register books if I only sell online?", Author = "Tomas P.", Posted = Ago(120), Votes = 8,
                Tags = new[] { "COR / Books", "Sole proprietor" }, Context = "Graduated + OSD · Percentage Tax",
                Body = "I sell products through marketplaces and my own social media page. Everything is paid by e-wallet. Do I still need books of accounts and receipts?",
                Replies = new()
                {
                    new() { Id = 1, Author = "Mica S.", Posted = Ago(110), IsAccepted = true, Body = "Yes, being online doesn’t change it. You still need books and a way to issue receipts or invoices. The books and receipts guide here walks through the setup." },
                },
            },
            new()
            {
                Id = 7, Title = "A client didn’t give me Form 2307. Can I still claim the credit?", Author = "Jun R.", Posted = Ago(160), Votes = 21,
                Tags = new[] { "Freelancer" }, Context = "8% flat income tax · Income tax only",
                Body = "A client withheld tax from my payments for the last two quarters but never sent a 2307. Can I still use the withheld amount against my tax?",
                Replies = new()
                {
                    new() { Id = 1, Author = "BIRa helper", Role = "Helper", Posted = Ago(150), IsVerified = true,
                            Body = "You need the certificate to claim the credit, so ask the client to issue the 2307 for each period. Keep a record of your requests. Without it, the withheld amount can’t be credited on your return." },
                },
            },
        };
    }
}
