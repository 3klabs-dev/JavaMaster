namespace JavaMaster.Api.Services;

/// <summary>
/// A small per-player limit for code submissions. It protects the single
/// JavaRunnerService from one tab or one learner flooding it with runs.
/// The limit is in memory, like LoginThrottle, which is enough for one server.
/// </summary>
public sealed class CodeSubmissionLimiter
{
    private const int Limit = 10;
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    private readonly Dictionary<int, Queue<DateTime>> _hits = new();
    private readonly object _gate = new();

    public bool TryAcquire(int userId)
    {
        lock (_gate)
        {
            var now = DateTime.UtcNow;
            if (!_hits.TryGetValue(userId, out var hits))
            {
                hits = new Queue<DateTime>();
                _hits[userId] = hits;
            }

            while (hits.Count > 0 && now - hits.Peek() >= Window)
                hits.Dequeue();

            if (hits.Count >= Limit) return false;

            hits.Enqueue(now);
            return true;
        }
    }
}
