namespace BIRa.Models;

public enum ArticleKind
{
    /// A regulatory or filing update with "what changed" and "who it affects".
    Update,

    /// A plain-language explainer.
    Explainer,
}

/// One item in the knowledge hub.
public class Article
{
    public string Id { get; set; } = "";
    public ArticleKind Kind { get; set; }
    public string Title { get; set; } = "";
    public string Summary { get; set; } = "";

    /// Topic tags. "Everyone" means it applies to every business.
    public string[] Tags { get; set; } = Array.Empty<string>();

    /// Shown as text, e.g. "Apr 2024".
    public string Published { get; set; } = "";

    public int ReadMinutes { get; set; }

    /// For updates: the issuance it comes from, e.g. "RR 6-2024".
    public string? Source { get; set; }

    // Update-only fields
    public string? WhatChanged { get; set; }
    public string? WhoItAffects { get; set; }
    public string[] WhatToDo { get; set; } = Array.Empty<string>();

    // Explainer-only field: one string per paragraph
    public string[] Body { get; set; } = Array.Empty<string>();

    /// Links into other parts of the app.
    public (string Label, string Href)[] Related { get; set; } = Array.Empty<(string, string)>();
}
