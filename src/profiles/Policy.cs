using System.Collections.Concurrent;

namespace ZeroRoute;

// Remember a bounded number of failure counters only for the lifetime of the worker.
internal sealed class Policy(Settings settings)
{
    private readonly ConcurrentDictionary<string, int> failures = new();
    public int Select(string host)
    {
        if (!settings.Allows(host)) return 0;
        var initial = settings.Profile;
        if (settings.Mode == Mode.Custom) return initial;
        int count = failures.GetValueOrDefault(host);
        int variants = settings.Mode switch { Mode.Smart => 2, Mode.Compatibility or Mode.Discord => 3, _ => 1 };
        return count >= variants ? 0 : (initial - 1 + count) % 3 + 1;
    }
    public void Observe(string host, int profile, bool serverHello)
    {
        if (profile == 0 || settings.Mode == Mode.Custom) return;
        if (!serverHello && failures.Count < 256 && Select(host) == profile)
            failures.AddOrUpdate(host, 1, (_, n) => Math.Min(3, n + 1));
    }
}
