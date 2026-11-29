using BIRa.Models;
using Supabase.Postgrest;

namespace BIRa.Services;

/// <summary>
/// Admin-only: loads forum reports, and provides actions to verify, hide, or delete replies and threads.
/// Only usable when AuthState.IsAdmin is true.
/// </summary>
public class AdminState
{
    private readonly Supabase.Client db;
    private readonly AuthState auth;
    private readonly CommunityState community;
    private readonly List<ForumReportItem> reports = new();
    private bool loading;

    public AdminState(Supabase.Client db, AuthState auth, CommunityState community)
    {
        this.db = db;
        this.auth = auth;
        this.community = community;
    }

    public IReadOnlyList<ForumReportItem> Reports => reports;
    public bool IsLoaded { get; private set; }
    public string? ErrorMessage { get; private set; }
    public event Action? Changed;

    // ---------------------------------------------------------------- loading

    public async Task LoadAsync(bool force = false)
    {
        if (loading || (IsLoaded && !force)) return;
        if (!auth.IsAdmin) return;

        loading = true;
        try
        {
            var rows = await db.From<ForumReportRow>()
                .Order(x => x.CreatedAt, Constants.Ordering.Descending)
                .Get();
            reports.Clear();
            reports.AddRange(rows.Models.Select(r => new ForumReportItem
            {
                Id = (int)r.Id,
                ReporterId = r.ReporterId,
                TargetType = r.TargetType,
                TargetId = (int)r.TargetId,
                Reason = r.Reason,
                Note = r.Note,
                Resolved = r.Resolved,
                CreatedAt = r.CreatedAt ?? DateTime.Now,
            }));
            IsLoaded = true;
            ErrorMessage = null;
        }
        catch
        {
            ErrorMessage = "Could not load reports.";
        }
        finally
        {
            loading = false;
        }
        Changed?.Invoke();
    }

    // ---------------------------------------------------------------- actions

    public async Task VerifyReplyAsync(int replyId, bool verify)
    {
        try
        {
            var fn = verify ? "verify_reply" : "unverify_reply";
            await db.Rpc(fn, new Dictionary<string, object> { ["p_reply_id"] = (long)replyId });
            community.ApplyReplyVerified(replyId, verify);
            ErrorMessage = null;
            Changed?.Invoke();
        }
        catch { ErrorMessage = "Could not update reply."; Changed?.Invoke(); }
    }

    public async Task HideThreadAsync(int threadId, bool hide)
    {
        try
        {
            await db.Rpc("set_thread_hidden", new Dictionary<string, object>
            {
                ["p_thread_id"] = (long)threadId,
                ["p_hidden"] = hide,
            });
            community.ApplyThreadHidden(threadId, hide);
            ErrorMessage = null;
            Changed?.Invoke();
        }
        catch { ErrorMessage = "Could not update thread."; Changed?.Invoke(); }
    }

    public async Task DeleteThreadAsync(int threadId)
    {
        try
        {
            await db.Rpc("delete_thread", new Dictionary<string, object> { ["p_thread_id"] = (long)threadId });
            community.ApplyThreadDeleted(threadId);
            ErrorMessage = null;
            Changed?.Invoke();
        }
        catch { ErrorMessage = "Could not delete thread."; Changed?.Invoke(); }
    }

    public async Task HideReplyAsync(int replyId, bool hide)
    {
        try
        {
            await db.Rpc("set_reply_hidden", new Dictionary<string, object>
            {
                ["p_reply_id"] = (long)replyId,
                ["p_hidden"] = hide,
            });
            community.ApplyReplyHidden(replyId, hide);
            ErrorMessage = null;
            Changed?.Invoke();
        }
        catch { ErrorMessage = "Could not update reply."; Changed?.Invoke(); }
    }

    public async Task DeleteReplyAsync(int replyId)
    {
        try
        {
            await db.Rpc("delete_reply", new Dictionary<string, object> { ["p_reply_id"] = (long)replyId });
            community.ApplyReplyDeleted(replyId);
            ErrorMessage = null;
            Changed?.Invoke();
        }
        catch { ErrorMessage = "Could not delete reply."; Changed?.Invoke(); }
    }

    public async Task ResolveReportAsync(int reportId)
    {
        try
        {
            await db.Rpc("resolve_report", new Dictionary<string, object> { ["p_report_id"] = (long)reportId });
            var r = reports.FirstOrDefault(x => x.Id == reportId);
            if (r is not null) r.Resolved = true;
            ErrorMessage = null;
            Changed?.Invoke();
        }
        catch { ErrorMessage = "Could not resolve report."; Changed?.Invoke(); }
    }
}

public class ForumReportItem
{
    public int Id { get; set; }
    public string ReporterId { get; set; } = "";
    public string TargetType { get; set; } = "";
    public int TargetId { get; set; }
    public string Reason { get; set; } = "";
    public string? Note { get; set; }
    public bool Resolved { get; set; }
    public DateTime CreatedAt { get; set; }
}