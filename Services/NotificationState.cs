using System.Text.Json;
using BIRa.Models;
using Microsoft.JSInterop;

namespace BIRa.Services;

/// <summary>
/// Surfaces upcoming/overdue deadline reminders from WorkspaceState and
/// replies to the user's forum threads from CommunityState.
/// </summary>
public class NotificationState
{
    private readonly Supabase.Client db;
    private readonly AuthState auth;
    private readonly WorkspaceState workspace;
    private readonly CommunityState community;
    private readonly IJSRuntime js;
    private NotificationPrefs prefs = new();
    private HashSet<int> seenReplyIds = new();
    private string? loadedFor;
    private bool loaded;

    public NotificationState(
        Supabase.Client db,
        AuthState auth,
        WorkspaceState workspace,
        CommunityState community,
        IJSRuntime js)
    {
        this.db = db;
        this.auth = auth;
        this.workspace = workspace;
        this.community = community;
        this.js = js;
        workspace.Changed += OnDataChanged;
        community.Changed += OnDataChanged;
        auth.Changed += OnAuthChanged;
    }

    public NotificationPrefs Prefs => prefs;
    public event Action? Changed;

    public IReadOnlyList<NotificationItem> Items { get; private set; } = Array.Empty<NotificationItem>();

    public IReadOnlyList<ReplyNotificationItem> ReplyItems { get; private set; } = Array.Empty<ReplyNotificationItem>();

    public int UnreadReplyCount => ReplyItems.Count(r => !r.IsRead);

    public int UnreadCount => Items.Count(n => !n.IsFiled) + UnreadReplyCount;

    // ---------------------------------------------------------------- loading

    public async Task LoadAsync()
    {
        if (loaded && loadedFor == auth.UserId) return;
        await LoadPrefsAsync();
        await LoadSeenRepliesAsync();
        loadedFor = auth.UserId;
        loaded = true;
        Refresh();
        await community.LoadAsync();
    }

    private async Task LoadPrefsAsync()
    {
        prefs = new NotificationPrefs();
        var userId = auth.UserId;
        if (userId is null) return;
        try
        {
            var result = await db.From<NotificationPrefRow>()
                .Where(r => r.UserId == userId)
                .Get();
            var row = result.Models.FirstOrDefault();
            if (row is not null)
            {
                prefs = new NotificationPrefs
                {
                    DaysBeforeDue = row.DaysBefore,
                    EmailEnabled = row.EmailEnabled,
                };
            }
        }
        catch { /* use defaults */ }
    }

    // ---------------------------------------------------------------- saving prefs

    public async Task<bool> SavePrefsAsync(NotificationPrefs p)
    {
        prefs = p;
        Refresh();

        var userId = auth.UserId;
        if (userId is null) return false;

        try
        {
            await db.From<NotificationPrefRow>().Upsert(new NotificationPrefRow
            {
                UserId = userId,
                DaysBefore = p.DaysBeforeDue,
                EmailEnabled = p.EmailEnabled,
            });
            return true;
        }
        catch
        {
            return false;
        }
    }

    // ---------------------------------------------------------------- computing items

    private void Refresh()
    {
        var today = workspace.Today;
        var items = new List<NotificationItem>();

        foreach (var business in workspace.Businesses)
        {
            foreach (var d in workspace.DeadlinesFor(business.Id))
            {
                var status = d.StatusOn(today);
                if (d.IsFiled) continue;
                if (status == DeadlineStatus.Overdue ||
                    (d.DueDate.DayNumber - today.DayNumber) <= prefs.DaysBeforeDue)
                {
                    items.Add(new NotificationItem(d, business, today));
                }
            }
        }

        Items = items.OrderBy(n => n.Deadline.DueDate).ToList();

        var userId = auth.UserId;
        if (userId is null)
        {
            ReplyItems = Array.Empty<ReplyNotificationItem>();
        }
        else
        {
            ReplyItems = community.Threads
                .Where(t => !t.IsHidden && t.UserId == userId)
                .SelectMany(t => t.Replies
                    .Where(r => !r.IsHidden && r.UserId != userId)
                    .Select(r => new ReplyNotificationItem(t, r, seenReplyIds.Contains(r.Id))))
                .OrderByDescending(x => x.Reply.Posted)
                .ToList();
        }

        Changed?.Invoke();
    }

    // ---------------------------------------------------------------- seen reply state

    private string SeenStorageKey => $"bira-seen-replies-{auth.UserId ?? "anon"}";

    private async Task LoadSeenRepliesAsync()
    {
        seenReplyIds = new HashSet<int>();
        if (auth.UserId is null) return;
        try
        {
            var raw = await js.InvokeAsync<string?>("localStorage.getItem", SeenStorageKey);
            if (!string.IsNullOrWhiteSpace(raw))
            {
                var ids = JsonSerializer.Deserialize<List<int>>(raw);
                if (ids is not null) seenReplyIds = new HashSet<int>(ids);
            }
        }
        catch { /* ignore JS / parse errors */ }
    }

    private async Task SaveSeenRepliesAsync()
    {
        if (auth.UserId is null) return;
        try
        {
            var json = JsonSerializer.Serialize(seenReplyIds);
            await js.InvokeVoidAsync("localStorage.setItem", SeenStorageKey, json);
        }
        catch { }
    }

    public async Task MarkReplyReadAsync(int replyId)
    {
        if (!seenReplyIds.Add(replyId)) return;
        Refresh();
        await SaveSeenRepliesAsync();
    }

    public async Task MarkThreadRepliesReadAsync(int threadId)
    {
        var changed = false;
        foreach (var item in ReplyItems.Where(x => x.Thread.Id == threadId && !x.IsRead))
        {
            if (seenReplyIds.Add(item.Reply.Id)) changed = true;
        }
        if (!changed) return;
        Refresh();
        await SaveSeenRepliesAsync();
    }

    public async Task MarkAllRepliesReadAsync()
    {
        var changed = false;
        foreach (var item in ReplyItems)
        {
            if (seenReplyIds.Add(item.Reply.Id)) changed = true;
        }
        if (!changed) return;
        Refresh();
        await SaveSeenRepliesAsync();
    }

    private void OnDataChanged() => Refresh();

    private void OnAuthChanged()
    {
        if (!auth.IsSignedIn || (loadedFor is not null && loadedFor != auth.UserId))
        {
            prefs = new NotificationPrefs();
            seenReplyIds = new HashSet<int>();
            Items = Array.Empty<NotificationItem>();
            ReplyItems = Array.Empty<ReplyNotificationItem>();
            loaded = false;
            loadedFor = null;
            Changed?.Invoke();
        }
    }
}

/// <summary>One deadline notification card's data.</summary>
public record NotificationItem(BIRa.Models.Deadline Deadline, Business Business, DateOnly Today)
{
    public bool IsOverdue => Deadline.StatusOn(Today) == DeadlineStatus.Overdue;
    public bool IsFiled => Deadline.IsFiled;
    public string RelativeText => Deadline.RelativeText(Today);
}

/// <summary>One post-reply notification card's data.</summary>
public record ReplyNotificationItem(ForumThread Thread, ForumReply Reply, bool IsRead);
