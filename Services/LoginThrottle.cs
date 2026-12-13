namespace JavaMaster.Api.Services;

/// <summary>
/// A small in-memory lockout for one username. Three failed logins inside
/// fifteen minutes lock that username for fifteen minutes, so guessing a
/// password is slow even without a shared cache. In a multi-server setup this
/// would move to a distributed store.
/// </summary>
public sealed class LoginThrottle
{
    private const int MaxFailures = 3;
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

    private sealed class Entry
    {
        public int Failures;
        public DateTime FirstFailureUtc;
        public DateTime LockedUntilUtc;
    }

    private readonly Dictionary<string, Entry> _entries = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _gate = new();

    public bool IsLocked(string key)
    {
        lock (_gate)
        {
            if (!_entries.TryGetValue(key, out var entry)) return false;

            var now = DateTime.UtcNow;
            if (entry.LockedUntilUtc > now) return true;

            // The lock has run out, so the next failure starts a fresh window.
            if (entry.LockedUntilUtc != default && entry.LockedUntilUtc <= now)
            {
                _entries.Remove(key);
                return false;
            }

            // No lock, but the failure window may still be open: keep the count.
            if (now - entry.FirstFailureUtc > Window)
            {
                _entries.Remove(key);
                return false;
            }

            return false;
        }
    }

    public void RecordFailure(string key)
    {
        lock (_gate)
        {
            var now = DateTime.UtcNow;
            if (!_entries.TryGetValue(key, out var entry) || now - entry.FirstFailureUtc > Window)
            {
                entry = new Entry { FirstFailureUtc = now };
                _entries[key] = entry;
            }

            entry.Failures++;
            if (entry.Failures >= MaxFailures)
                entry.LockedUntilUtc = now.Add(Window);
        }
    }

    public void Reset(string key)
    {
        lock (_gate) _entries.Remove(key);
    }
}
