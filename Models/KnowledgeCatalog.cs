namespace BIRa.Models;

/// Sample knowledge hub content. Replace with a real feed when one exists.
/// Updates summarize the EOPT Act changes. Always verify against the official issuance.
public static class KnowledgeCatalog
{
    public const string Everyone = "Everyone";

    public static readonly List<Article> All = new()
    {
        // ---------------------------------------------------------------- updates
        new()
        {
            Id = "reduced-penalties", Kind = ArticleKind.Update, Published = "Apr 2024", Source = "RR 6-2024", ReadMinutes = 2,
            Title = "Lower penalties for micro and small taxpayers",
            Summary = "Filing late costs less if your yearly gross sales are under ₱20 million.",
            Tags = new[] { "Penalties", "Filing", Everyone },
            WhatChanged = "The surcharge for late filing or payment is 10% instead of 25%, and yearly interest is 6% instead of 12%.",
            WhoItAffects = "Taxpayers with annual gross sales under ₱20 million (micro and small).",
            WhatToDo = new[] { "Check which size you fall under.", "Use the penalty calculator to see what a late filing could cost.", "Still file on time. A compromise penalty and interest can apply." },
            Related = new[] { ("Open the penalty calculator", "/estimator?tab=penalty") },
        },
        new()
        {
            Id = "taxpayer-classes", Kind = ArticleKind.Update, Published = "Apr 2024", Source = "RR 8-2024", ReadMinutes = 2,
            Title = "Taxpayers are classified as micro, small, medium or large",
            Summary = "Your size depends on yearly gross sales, and it decides which special rules apply to you.",
            Tags = new[] { "Registration", "Forms", Everyone },
            WhatChanged = "Micro is under ₱3M, small is ₱3M to under ₱20M, medium is ₱20M to under ₱1B, and large is ₱1B and above. New taxpayers generally start as micro, except VAT-registered ones, who start as small.",
            WhoItAffects = "Every registered taxpayer.",
            WhatToDo = new[] { "Find your size from your gross sales.", "The estimator picks your size automatically from the gross sales you enter." },
            Related = new[] { ("Try the estimator", "/estimator") },
        },
        new()
        {
            Id = "file-anywhere", Kind = ArticleKind.Update, Published = "Apr 2024", Source = "RR 4-2024", ReadMinutes = 2,
            Title = "File and pay at any RDO or authorized bank",
            Summary = "You’re no longer tied to the RDO where you registered.",
            Tags = new[] { "Filing", "Deadlines", Everyone },
            WhatChanged = "Returns and payments can be made at any RDO or authorized agent bank, and the 25% surcharge for filing at the wrong venue no longer applies.",
            WhoItAffects = "Anyone who files returns or pays tax.",
            WhatToDo = new[] { "Use whichever official channel is easiest for you.", "Keep your proof of filing and payment." },
            Related = new[] { ("Quarterly filing prep", "/guides?guide=quarterly-filing") },
        },
        new()
        {
            Id = "withholding-timing", Kind = ArticleKind.Update, Published = "Apr 2024", Source = "RR 4-2024", ReadMinutes = 2,
            Title = "Withholding tax follows when income becomes payable",
            Summary = "Your clients may withhold earlier, which can change when you receive Form 2307.",
            Tags = new[] { "Withholding", "Freelancer", "Forms" },
            WhatChanged = "The timing of withholding follows when the income becomes payable, not only when it is paid.",
            WhoItAffects = "Freelancers and professionals whose clients withhold tax from their fees.",
            WhatToDo = new[] { "Ask clients for their Form 2307 each quarter.", "Match each certificate to the period it covers." },
            Related = new[] { ("Collect Form 2307", "/guides?guide=form-2307") },
        },
        new()
        {
            Id = "withholding-deduction", Kind = ArticleKind.Update, Published = "Apr 2024", Source = "RR 4-2024", ReadMinutes = 2,
            Title = "Missing withholding no longer blocks a deduction",
            Summary = "An expense can still be deducted even if tax wasn’t withheld on it.",
            Tags = new[] { "Graduated rates", "Withholding" },
            WhatChanged = "Not withholding tax on a payment is no longer, by itself, a reason to disallow that expense as a deduction.",
            WhoItAffects = "Businesses claiming itemized deductions.",
            WhatToDo = new[] { "Keep invoices and receipts for every expense.", "Compare regimes in the estimator with your real expenses." },
            Related = new[] { ("Compare regimes", "/estimator") },
        },
        new()
        {
            Id = "registration-fee", Kind = ArticleKind.Update, Published = "Jan 2024", Source = "RA 11976", ReadMinutes = 1,
            Title = "No more annual registration fee",
            Summary = "The yearly fee paid with BIR Form 0605 was removed.",
            Tags = new[] { "Registration", Everyone },
            WhatChanged = "The Ease of Paying Taxes Act removed the annual registration fee that businesses used to pay every year.",
            WhoItAffects = "Anyone with a BIR registration.",
            WhatToDo = new[] { "You no longer need to budget for it or look for a 0605 deadline.", "Confirm with your RDO if you’re unsure." },
            Related = new[] { ("Read your COR", "/hub?article=reading-your-cor") },
        },

        // ---------------------------------------------------------------- explainers
        new()
        {
            Id = "eight-or-graduated", Kind = ArticleKind.Explainer, Published = "Explainer", ReadMinutes = 4,
            Title = "8% or graduated rates: how to choose",
            Summary = "Many freelancers can pick between a flat 8% and regular rates. Here’s how to think about it.",
            Tags = new[] { "Freelancer", "8% option", "Graduated rates" },
            Body = new[]
            {
                "Many freelancers and self-employed people can choose between a flat 8% and regular graduated rates. The 8% option is open if your gross sales and receipts are ₱3 million or less and you’re not VAT-registered.",
                "With 8%, you pay 8% of your gross receipts above ₱250,000 for the year, if you earn only from self-employment. It replaces both income tax and percentage tax, and you don’t need to prove expenses for the tax.",
                "With graduated rates, you pay tax on your net income, either after a standard 40% deduction (OSD) or after your actual documented expenses. You’ll usually pay percentage tax or VAT on top.",
                "Low expenses tend to favor 8%. High expenses can favor itemized deductions. The estimator shows all three side by side with your own numbers.",
            },
            Related = new[] { ("Compare regimes", "/estimator") },
        },
        new()
        {
            Id = "percentage-or-vat", Kind = ArticleKind.Explainer, Published = "Explainer", ReadMinutes = 4,
            Title = "Percentage tax or VAT? A plain-words guide",
            Summary = "Two different business taxes, and which one your COR says you file.",
            Tags = new[] { "Percentage Tax", "VAT", "Filing" },
            Body = new[]
            {
                "Percentage tax is a tax on your gross receipts, filed each quarter on Form 2551Q. It applies to many small businesses that aren’t VAT-registered, and it isn’t charged on top of the 8% option.",
                "VAT is a tax on your sales, filed each quarter on Form 2550Q. You charge VAT to customers, then subtract the VAT you paid on business purchases (input VAT) and pay the difference.",
                "VAT registration is required once your yearly sales pass ₱3 million, and some businesses register earlier by choice. Your COR lists which one you’re registered for.",
            },
            Related = new[] { ("Check your regime", "/businesses") },
        },
        new()
        {
            Id = "form-2307", Kind = ArticleKind.Explainer, Published = "Explainer", ReadMinutes = 3,
            Title = "Form 2307: what it is and why it matters",
            Summary = "The certificate that proves a client already sent part of your tax to the BIR.",
            Tags = new[] { "Withholding", "Forms", "Freelancer" },
            Body = new[]
            {
                "Some clients, usually companies, withhold a small percentage of what they pay you and send it to the BIR on your behalf. Form 2307 is the certificate that shows how much they withheld.",
                "You can claim those amounts as credits against the income tax you owe. Without the certificate, you can’t claim the credit, so ask for one every time.",
                "Check each certificate for your correct name, TIN, the period covered and the amount withheld, and keep copies of everything.",
            },
            Related = new[] { ("Collect Form 2307", "/guides?guide=form-2307") },
        },
        new()
        {
            Id = "reading-your-cor", Kind = ArticleKind.Explainer, Published = "Explainer", ReadMinutes = 3,
            Title = "Reading your Certificate of Registration (Form 2303)",
            Summary = "Your COR tells you which forms to file. Here’s where to look.",
            Tags = new[] { "Registration", "Forms", Everyone },
            Body = new[]
            {
                "Your Certificate of Registration, BIR Form 2303, is the document that lists your registered details. Keep it handy, and display it where you do business.",
                "Look for your RDO code near the top. It’s a 3-digit number that tells you which Revenue District Office you’re registered with.",
                "The tax types section lists the returns you’re registered to file, such as income tax, percentage tax or VAT. Match your business settings here to what it says.",
            },
            Related = new[] { ("My businesses", "/businesses") },
        },
        new()
        {
            Id = "missed-deadline", Kind = ArticleKind.Explainer, Published = "Explainer", ReadMinutes = 3,
            Title = "Missed a deadline? What to do next",
            Summary = "Late is better than never. Here’s a calm way to handle it.",
            Tags = new[] { "Penalties", "Deadlines", Everyone },
            Body = new[]
            {
                "File and pay as soon as you can. Surcharge and interest grow with time, and interest is counted by the day.",
                "Even if you have no tax to pay, you should still file the return. A late filing can carry a compromise penalty, which is a fixed amount from the BIR’s schedule.",
                "Use the penalty calculator to see what the delay could add, and keep proof of your filing and payment.",
            },
            Related = new[] { ("Open the penalty calculator", "/estimator?tab=penalty") },
        },
        new()
        {
            Id = "receipts-and-books", Kind = ArticleKind.Explainer, Published = "Explainer", ReadMinutes = 4,
            Title = "Receipts, invoices and your books: the basics",
            Summary = "The records the BIR expects, and simple habits that keep them tidy.",
            Tags = new[] { "Books and receipts", "Registration" },
            Body = new[]
            {
                "Customers should get a receipt or invoice from you for every sale, and you keep the duplicate. Ask your RDO how to get yours authorized.",
                "Your books of accounts record your sales and expenses. They should be registered with your RDO before you use them, whether you keep them by hand or on a computer.",
                "A few minutes each week is easier than a whole quarter at once. Photograph paper receipts so they don’t fade, and keep records for as long as the BIR requires.",
            },
            Related = new[] { ("Books and receipts setup", "/guides?guide=books-receipts") },
        },
        new()
        {
            Id = "salary-plus-side-income", Kind = ArticleKind.Explainer, Published = "Explainer", ReadMinutes = 4,
            Title = "Salary plus side income: what changes",
            Summary = "Working a day job and freelancing? A few rules work differently for you.",
            Tags = new[] { "Mixed income", "Freelancer", "8% option" },
            Body = new[]
            {
                "Your employer already withholds tax on your salary. Your freelance or business income is separate, and you’re responsible for reporting and paying tax on it.",
                "If you choose the 8% option as a mixed-income earner, the ₱250,000 allowance doesn’t apply. The 8% is computed on your gross business receipts.",
                "Tell the BIR you have both kinds of income when you register, since it affects which forms you use.",
            },
            Related = new[] { ("Try it in the estimator", "/estimator"), ("Register your business", "/guides?guide=register") },
        },
    };

    /// Filter tags shown on the page, most useful first. "Everyone" is not a filter.
    public static readonly string[] Tags = All
        .SelectMany(a => a.Tags)
        .Where(t => t != Everyone)
        .GroupBy(t => t)
        .OrderByDescending(g => g.Count())
        .ThenBy(g => g.Key)
        .Select(g => g.Key)
        .ToArray();

    public static Article? Find(string? id) => All.FirstOrDefault(a => a.Id == id);

    /// Tags that describe a business, used to work out which items affect it.
    public static IEnumerable<string> TagsFor(Business business)
    {
        if (business.Kind is "Freelancer" or "Self-employed professional") yield return "Freelancer";

        yield return business.Regime == BusinessOptions.Flat8 ? "8% option" : "Graduated rates";

        if (business.TaxType == BusinessOptions.PercentageTax) yield return "Percentage Tax";
        if (business.TaxType == BusinessOptions.Vat) yield return "VAT";
    }

    public static bool AppliesTo(Article article, Business business) =>
        article.Tags.Contains(Everyone) || article.Tags.Intersect(TagsFor(business)).Any();
}
