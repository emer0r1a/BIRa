using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace BIRa.Services;

// Table rows as Supabase returns them. They mirror bira-supabase-schema.sql.
// The app's own models (Business, Deadline, ForumThread...) are mapped from these in
// WorkspaceState and CommunityState, so pages never see database types.

[Table("businesses")]
public class BusinessRow : BaseModel
{
    [PrimaryKey("id", false)]
    public long Id { get; set; }

    [Column("user_id")]
    public string UserId { get; set; } = "";

    [Column("name")]
    public string Name { get; set; } = "";

    [Column("kind")]
    public string Kind { get; set; } = "";

    [Column("regime")]
    public string Regime { get; set; } = "";

    [Column("tax_type")]
    public string TaxType { get; set; } = "";

    [Column("rdo_code")]
    public string RdoCode { get; set; } = "";

    [Column("rdo_name")]
    public string RdoName { get; set; } = "";

    [Column("avatar_color")]
    public int AvatarColor { get; set; }

    [Column("created_at", ignoreOnInsert: true, ignoreOnUpdate: true)]
    public DateTime? CreatedAt { get; set; }
}

[Table("deadlines")]
public class DeadlineRow : BaseModel
{
    [PrimaryKey("id", false)]
    public long Id { get; set; }

    [Column("business_id")]
    public long BusinessId { get; set; }

    [Column("form_code")]
    public string FormCode { get; set; } = "";

    [Column("title")]
    public string Title { get; set; } = "";

    [Column("period")]
    public string Period { get; set; } = "";

    [Column("due_date")]
    public DateTime DueDate { get; set; }

    [Column("adjustment_note")]
    public string? AdjustmentNote { get; set; }

    [Column("is_filed")]
    public bool IsFiled { get; set; }

    [Column("filed_on")]
    public DateTime? FiledOn { get; set; }

    [Column("requirements")]
    public List<string> Requirements { get; set; } = new();

    [Column("created_at", ignoreOnInsert: true, ignoreOnUpdate: true)]
    public DateTime? CreatedAt { get; set; }
}

[Table("guide_progress")]
public class GuideProgressRow : BaseModel
{
    [Column("business_id")]
    public long BusinessId { get; set; }

    [Column("guide_id")]
    public string GuideId { get; set; } = "";

    [Column("step_id")]
    public string StepId { get; set; } = "";

    [Column("completed_at", ignoreOnInsert: true, ignoreOnUpdate: true)]
    public DateTime? CompletedAt { get; set; }
}

[Table("forum_threads")]
public class ThreadRow : BaseModel
{
    [PrimaryKey("id", false)]
    public long Id { get; set; }

    [Column("user_id")]
    public string UserId { get; set; } = "";

    // Filled in by a database trigger, so it can't be faked.
    [Column("author_name", ignoreOnInsert: true, ignoreOnUpdate: true)]
    public string AuthorName { get; set; } = "";

    [Column("title")]
    public string Title { get; set; } = "";

    [Column("body")]
    public string Body { get; set; } = "";

    [Column("tags")]
    public List<string> Tags { get; set; } = new();

    [Column("context")]
    public string? Context { get; set; }

    [Column("created_at", ignoreOnInsert: true, ignoreOnUpdate: true)]
    public DateTime? CreatedAt { get; set; }
}

[Table("forum_replies")]
public class ReplyRow : BaseModel
{
    [PrimaryKey("id", false)]
    public long Id { get; set; }

    [Column("thread_id")]
    public long ThreadId { get; set; }

    [Column("user_id")]
    public string UserId { get; set; } = "";

    [Column("author_name", ignoreOnInsert: true, ignoreOnUpdate: true)]
    public string AuthorName { get; set; } = "";

    // role, is_verified and is_accepted keep their database defaults on insert.
    [Column("role", ignoreOnInsert: true, ignoreOnUpdate: true)]
    public string Role { get; set; } = "Member";

    [Column("body")]
    public string Body { get; set; } = "";

    [Column("is_verified", ignoreOnInsert: true, ignoreOnUpdate: true)]
    public bool IsVerified { get; set; }

    [Column("is_accepted", ignoreOnInsert: true, ignoreOnUpdate: true)]
    public bool IsAccepted { get; set; }

    [Column("created_at", ignoreOnInsert: true, ignoreOnUpdate: true)]
    public DateTime? CreatedAt { get; set; }
}

[Table("forum_votes")]
public class VoteRow : BaseModel
{
    [Column("thread_id")]
    public long ThreadId { get; set; }

    [Column("user_id")]
    public string UserId { get; set; } = "";
}

/// The forum_thread_stats view (vote and reply counts). Read only.
[Table("forum_thread_stats")]
public class ThreadStatsRow : BaseModel
{
    [Column("thread_id")]
    public long ThreadId { get; set; }

    [Column("votes")]
    public int Votes { get; set; }

    [Column("reply_count")]
    public int ReplyCount { get; set; }

    [Column("status")]
    public string Status { get; set; } = "Open";
}

/// Small conversion helpers shared by the state classes.
internal static class Mapping
{
    /// A date column comes back as a DateTime at midnight. Keep just the date.
    public static DateOnly ToDate(DateTime value) => DateOnly.FromDateTime(value);

    public static DateTime FromDate(DateOnly value) =>
        DateTime.SpecifyKind(value.ToDateTime(TimeOnly.MinValue), DateTimeKind.Unspecified);

    /// Timestamps are stored in UTC. Show them in the visitor's time zone.
    public static DateTime ToLocal(DateTime? value)
    {
        if (value is null) return DateTime.Now;
        var v = value.Value;
        return v.Kind switch
        {
            DateTimeKind.Local => v,
            _ => DateTime.SpecifyKind(v, DateTimeKind.Utc).ToLocalTime(),
        };
    }
}
