using BIRa.Models;
using Supabase.Postgrest;

namespace BIRa.Services;

/// The forum's threads, replies and votes, kept in Supabase.
/// A copy lives in memory so the page is quick. Components subscribe to <see cref="Changed"/> to re-render.
public class CommunityState
{
    private readonly Supabase.Client db;
    private readonly AuthState auth;
    private readonly List<ForumThread> threads = new();
    private readonly HashSet<int> votedThreads = new();
    private string? loadedFor;
    private bool loading;

    public CommunityState(Supabase.Client db, AuthState auth)
    {
        this.db = db;
        this.auth = auth;
        auth.Changed += OnAuthChanged;
    }

    public IReadOnlyList<ForumThread> Threads => threads;

    public bool IsLoaded { get; private set; }

    public bool LoadFailed { get; private set; }

    /// A short message when the last save failed. Shown as a banner.
    public string? ErrorMessage { get; private set; }

    public event Action? Changed;

    public ForumThread? Find(int? id) => threads.FirstOrDefault(t => t.Id == id);

    public bool HasVoted(int threadId) => votedThreads.Contains(threadId);

    // ---------------------------------------------------------------- loading

    public async Task LoadAsync(bool force = false)
    {
        if (loading) return;
        if (IsLoaded && !force && loadedFor == auth.UserId) return;

        loading = true;
        LoadFailed = false;
        try
        {
            var threadRows = await db.From<ThreadRow>().Order(x => x.CreatedAt, Constants.Ordering.Descending).Get();
            var replyRows = await db.From<ReplyRow>().Order(x => x.CreatedAt, Constants.Ordering.Ascending).Get();
            var statRows = await db.From<ThreadStatsRow>().Get();
            var voteRows = await db.From<VoteRow>().Get();

            var votes = statRows.Models.ToDictionary(s => s.ThreadId, s => s.Votes);
            var repliesByThread = replyRows.Models.GroupBy(r => r.ThreadId).ToDictionary(g => g.Key, g => g.Select(ToReply).ToList());

            threads.Clear();
            threads.AddRange(threadRows.Models.Select(t => ToThread(
                t,
                votes.TryGetValue(t.Id, out var v) ? v : 0,
                repliesByThread.TryGetValue(t.Id, out var r) ? r : new List<ForumReply>())));

            votedThreads.Clear();
            foreach (var vote in voteRows.Models) votedThreads.Add((int)vote.ThreadId);

            loadedFor = auth.UserId;
            IsLoaded = true;
            ErrorMessage = null;
        }
        catch (Exception)
        {
            LoadFailed = true;
            IsLoaded = false;
        }
        finally
        {
            loading = false;
        }

        Changed?.Invoke();
    }

    private void OnAuthChanged()
    {
        if (!auth.IsSignedIn || (loadedFor is not null && loadedFor != auth.UserId))
        {
            threads.Clear();
            votedThreads.Clear();
            loadedFor = null;
            IsLoaded = false;
            LoadFailed = false;
            ErrorMessage = null;
            Changed?.Invoke();
        }
    }

    public void DismissError()
    {
        ErrorMessage = null;
        Changed?.Invoke();
    }

    private void Fail(string message)
    {
        ErrorMessage = message;
        Changed?.Invoke();
    }

    // ---------------------------------------------------------------- writing

    /// Posts a new question. Returns null if saving failed.
    public async Task<ForumThread?> AddThreadAsync(ThreadFormModel form, string? context)
    {
        var userId = auth.UserId;
        if (userId is null) return null;

        var rateLimitError = CheckRateLimit();
        if (rateLimitError is not null) { Fail(rateLimitError); return null; }

        try
        {
            var inserted = await db.From<ThreadRow>().Insert(new ThreadRow
            {
                UserId = userId,
                Title = form.Title.Trim(),
                Body = form.Body.Trim(),
                Tags = form.Tags.ToList(),
                Context = form.IncludeContext && !string.IsNullOrWhiteSpace(context) ? context : null,
            });

            var row = inserted.Models.FirstOrDefault() ?? throw new InvalidOperationException("No row returned.");
            var thread = ToThread(row, 0, new List<ForumReply>());
            threads.Insert(0, thread);
            RecordPost();
            Changed?.Invoke();
            return thread;
        }
        catch (Exception)
        {
            Fail("We couldn’t post your question. Please check it and try again.");
            return null;
        }
    }

    public async Task AddReplyAsync(int threadId, string body)
    {
        var userId = auth.UserId;
        var thread = Find(threadId);
        if (userId is null || thread is null || string.IsNullOrWhiteSpace(body)) return;

        var rateLimitError = CheckRateLimit();
        if (rateLimitError is not null) { Fail(rateLimitError); return; }

        try
        {
            var inserted = await db.From<ReplyRow>().Insert(new ReplyRow
            {
                ThreadId = threadId,
                UserId = userId,
                Body = body.Trim(),
            });

            var row = inserted.Models.FirstOrDefault() ?? throw new InvalidOperationException("No row returned.");
            thread.Replies.Add(ToReply(row));
            RecordPost();
            Changed?.Invoke();
        }
        catch (Exception)
        {
            Fail("We couldn’t post your reply. Please try again.");
        }
    }

    /// Marks one reply as the answer, or clears it if it was already accepted.
    /// The database only allows the person who asked to do this.
    public async Task ToggleAcceptedAsync(int threadId, int replyId)
    {
        var thread = Find(threadId);
        var reply = thread?.Replies.FirstOrDefault(r => r.Id == replyId);
        if (thread is null || reply is null) return;

        try
        {
            await db.Rpc("toggle_accepted_reply", new Dictionary<string, object> { ["p_reply_id"] = (long)replyId });
        }
        catch (Exception)
        {
            Fail("We couldn’t update the answer. Only the person who asked can mark one.");
            return;
        }

        var wasAccepted = reply.IsAccepted;
        foreach (var r in thread.Replies) r.IsAccepted = false;
        reply.IsAccepted = !wasAccepted;
        Changed?.Invoke();
    }

    /// Adds or removes your "helpful" vote. The page updates right away, and is put back if saving fails.
    public async Task ToggleVoteAsync(int threadId)
    {
        var thread = Find(threadId);
        var userId = auth.UserId;
        if (thread is null || userId is null) return;

        var wasVoted = votedThreads.Contains(threadId);
        if (wasVoted) { votedThreads.Remove(threadId); thread.Votes--; }
        else { votedThreads.Add(threadId); thread.Votes++; }
        Changed?.Invoke();

        try
        {
            if (wasVoted)
            {
                await db.From<VoteRow>()
                    .Filter("thread_id", Constants.Operator.Equals, threadId)
                    .Filter("user_id", Constants.Operator.Equals, userId)
                    .Delete();
            }
            else
            {
                await db.From<VoteRow>().Insert(new VoteRow { ThreadId = threadId, UserId = userId });
            }
        }
        catch (Exception)
        {
            if (wasVoted) { votedThreads.Add(threadId); thread.Votes++; }
            else { votedThreads.Remove(threadId); thread.Votes--; }
            Fail("We couldn’t save your vote. Please try again.");
        }
    }

    // ---------------------------------------------------------------- rate limiting

    private DateTime? _lastPostAt;
    private static readonly TimeSpan PostCooldown = TimeSpan.FromSeconds(60);

    /// Returns null if OK to post, or an error string if on cooldown.
    public string? CheckRateLimit()
    {
        if (_lastPostAt is { } last && DateTime.Now - last < PostCooldown)
        {
            var wait = (int)(PostCooldown - (DateTime.Now - last)).TotalSeconds + 1;
            return $"You're posting too quickly. Please wait {wait} seconds.";
        }
        return null;
    }

    private void RecordPost() => _lastPostAt = DateTime.Now;

    // ---------------------------------------------------------------- reporting

    public async Task<bool> ReportAsync(string targetType, int targetId, string reason, string? note)
    {
        var userId = auth.UserId;
        if (userId is null) return false;

        try
        {
            await db.From<ForumReportRow>().Insert(new ForumReportRow
            {
                ReporterId = userId,
                TargetType = targetType,
                TargetId = targetId,
                Reason = reason,
                Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
            });
            return true;
        }
        catch
        {
            Fail("We couldn't send your report. Please try again.");
            return false;
        }
    }

    // ---------------------------------------------------------------- admin local sync

    public void ApplyReplyVerified(int replyId, bool verified)
    {
        foreach (var t in threads)
        {
            var r = t.Replies.FirstOrDefault(x => x.Id == replyId);
            if (r is not null) { r.IsVerified = verified; break; }
        }
        Changed?.Invoke();
    }

    public void ApplyThreadHidden(int threadId, bool hidden)
    {
        var t = Find(threadId);
        if (t is not null) t.IsHidden = hidden;
        Changed?.Invoke();
    }

    public void ApplyThreadDeleted(int threadId)
    {
        var t = Find(threadId);
        if (t is not null) threads.Remove(t);
        Changed?.Invoke();
    }

    public void ApplyReplyHidden(int replyId, bool hidden)
    {
        foreach (var t in threads)
        {
            var r = t.Replies.FirstOrDefault(x => x.Id == replyId);
            if (r is not null) { r.IsHidden = hidden; break; }
        }
        Changed?.Invoke();
    }

    public void ApplyReplyDeleted(int replyId)
    {
        foreach (var t in threads)
        {
            var r = t.Replies.FirstOrDefault(x => x.Id == replyId);
            if (r is not null) { t.Replies.Remove(r); break; }
        }
        Changed?.Invoke();
    }

    // ---------------------------------------------------------------- editing

    public async Task UpdateThreadAsync(int threadId, string title, string body)
    {
        var thread = Find(threadId);
        if (thread is null || thread.UserId != auth.UserId) return;

        var oldTitle = thread.Title;
        var oldBody = thread.Body;
        thread.Title = title.Trim();
        thread.Body = body.Trim();
        thread.IsEdited = true;
        thread.EditedAt = DateTime.Now;
        Changed?.Invoke();

        try
        {
            await db.From<ThreadRow>()
                .Where(x => x.Id == threadId)
                .Set(x => x.Title, title.Trim())
                .Set(x => x.Body, body.Trim())
                .Set(x => x.IsEdited, true)
                .Set(x => x.EditedAt, (object?)DateTime.UtcNow)
                .Update();
        }
        catch
        {
            thread.Title = oldTitle;
            thread.Body = oldBody;
            thread.IsEdited = false;
            thread.EditedAt = null;
            Fail("We couldn't save your edit. Please try again.");
        }
    }

    public async Task UpdateReplyAsync(int threadId, int replyId, string body)
    {
        var reply = Find(threadId)?.Replies.FirstOrDefault(r => r.Id == replyId);
        if (reply is null || reply.UserId != auth.UserId) return;

        var oldBody = reply.Body;
        reply.Body = body.Trim();
        reply.IsEdited = true;
        reply.EditedAt = DateTime.Now;
        Changed?.Invoke();

        try
        {
            await db.From<ReplyRow>()
                .Where(x => x.Id == replyId)
                .Set(x => x.Body, body.Trim())
                .Set(x => x.IsEdited, true)
                .Set(x => x.EditedAt, (object?)DateTime.UtcNow)
                .Update();
        }
        catch
        {
            reply.Body = oldBody;
            reply.IsEdited = false;
            reply.EditedAt = null;
            Fail("We couldn't save your edit. Please try again.");
        }
    }

    // ---------------------------------------------------------------- mapping

    private static ForumThread ToThread(ThreadRow r, int votes, List<ForumReply> replies) => new()
    {
        Id = (int)r.Id,
        Title = r.Title,
        Body = r.Body,
        Author = r.AuthorName,
        UserId = r.UserId,
        Tags = (r.Tags ?? new List<string>()).ToArray(),
        Posted = Mapping.ToLocal(r.CreatedAt),
        Votes = votes,
        Context = r.Context,
        Replies = replies,
        IsHidden = r.IsHidden,
        IsEdited = r.IsEdited,
        EditedAt = r.EditedAt is { } e ? Mapping.ToLocal(e) : null,
    };

    private static ForumReply ToReply(ReplyRow r) => new()
    {
        Id = (int)r.Id,
        Author = r.AuthorName,
        UserId = r.UserId,
        Role = r.Role,
        Body = r.Body,
        Posted = Mapping.ToLocal(r.CreatedAt),
        IsVerified = r.IsVerified,
        IsAccepted = r.IsAccepted,
        IsHidden = r.IsHidden,
        IsEdited = r.IsEdited,
        EditedAt = r.EditedAt is { } e ? Mapping.ToLocal(e) : null,
    };
}
