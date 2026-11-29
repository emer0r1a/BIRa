namespace BIRa.Models;

public enum ThreadStatus
{
    Open,
    Solved,
    Verified,
}

public static class ThreadStatusExtensions
{
    public static string Label(this ThreadStatus s) => s switch
    {
        ThreadStatus.Verified => "Verified answer",
        ThreadStatus.Solved => "Solved",
        _ => "Open",
    };

    public static string BadgeClass(this ThreadStatus s) => s switch
    {
        ThreadStatus.Verified => "bg-[#001F3E] text-white",
        ThreadStatus.Solved => "bg-[#ADEE68] text-[#001F3E]",
        _ => "bg-[#DCEBFA] text-[#0A4F99]",
    };
}

public class ForumReply
{
    public int Id { get; set; }
    public string Author { get; set; } = "";

    /// The signed-in user's id, used to tell which replies are yours.
    public string UserId { get; set; } = "";

    /// "Member" or "Helper".
    public string Role { get; set; } = "Member";

    public string Body { get; set; } = "";
    public DateTime Posted { get; set; }

    /// Checked against official guidance.
    public bool IsVerified { get; set; }

    /// Chosen by the person who asked.
    public bool IsAccepted { get; set; }

    public bool IsHidden { get; set; }
    public bool IsEdited { get; set; }
    public DateTime? EditedAt { get; set; }
}

/// A question about a specific situation, with its replies.
public class ForumThread
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public string Author { get; set; } = "";

    /// The signed-in user's id, used to tell which threads are yours.
    public string UserId { get; set; } = "";
    public string[] Tags { get; set; } = Array.Empty<string>();
    public DateTime Posted { get; set; }

    /// "Helpful" votes.
    public int Votes { get; set; }

    /// Optional setup shared by the asker, e.g. "8% flat income tax · Income tax only".
    public string? Context { get; set; }

    public List<ForumReply> Replies { get; set; } = new();

    public bool IsHidden { get; set; }
    public bool IsEdited { get; set; }
    public DateTime? EditedAt { get; set; }

    public ThreadStatus Status =>
        Replies.Any(r => r.IsVerified) ? ThreadStatus.Verified :
        Replies.Any(r => r.IsAccepted) ? ThreadStatus.Solved :
        ThreadStatus.Open;
}
