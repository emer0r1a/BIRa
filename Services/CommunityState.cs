using BIRa.Models;

namespace BIRa.Services;

/// The forum's threads. Components subscribe to <see cref="Changed"/> to re-render.
public class CommunityState
{
    private readonly List<ForumThread> threads = ForumCatalog.CreateSample(DateTime.Now);
    private readonly HashSet<int> votedThreads = new();

    public IReadOnlyList<ForumThread> Threads => threads;

    public event Action? Changed;

    public ForumThread? Find(int? id) => threads.FirstOrDefault(t => t.Id == id);

    public ForumThread AddThread(ThreadFormModel form, string author, string? context)
    {
        var thread = new ForumThread
        {
            Id = threads.Count == 0 ? 1 : threads.Max(t => t.Id) + 1,
            Title = form.Title.Trim(),
            Body = form.Body.Trim(),
            Author = author,
            Tags = form.Tags.ToArray(),
            Posted = DateTime.Now,
            Context = form.IncludeContext ? context : null,
        };
        threads.Insert(0, thread);
        Changed?.Invoke();
        return thread;
    }

    public void AddReply(int threadId, string body, string author)
    {
        var thread = Find(threadId);
        if (thread is null || string.IsNullOrWhiteSpace(body)) return;

        thread.Replies.Add(new ForumReply
        {
            Id = thread.Replies.Count == 0 ? 1 : thread.Replies.Max(r => r.Id) + 1,
            Author = author,
            Body = body.Trim(),
            Posted = DateTime.Now,
        });
        Changed?.Invoke();
    }

    /// Marks one reply as the accepted answer, or clears it if it was already accepted.
    public void ToggleAccepted(int threadId, int replyId)
    {
        var thread = Find(threadId);
        var reply = thread?.Replies.FirstOrDefault(r => r.Id == replyId);
        if (thread is null || reply is null) return;

        var wasAccepted = reply.IsAccepted;
        foreach (var r in thread.Replies) r.IsAccepted = false;
        reply.IsAccepted = !wasAccepted;
        Changed?.Invoke();
    }

    public bool HasVoted(int threadId) => votedThreads.Contains(threadId);

    public void ToggleVote(int threadId)
    {
        var thread = Find(threadId);
        if (thread is null) return;

        if (votedThreads.Remove(threadId)) thread.Votes--;
        else
        {
            votedThreads.Add(threadId);
            thread.Votes++;
        }
        Changed?.Invoke();
    }
}
