namespace Cdax.Settings;

/// <summary>Keeps audit entries in memory, in arrival order. For tests and tools; not durable.</summary>
public sealed class InMemorySettingAuditSink : ISettingAuditSink
{
    private readonly List<SettingChangeAudit> _entries = [];
    private readonly Lock _gate = new();

    /// <summary>A copy of the entries appended so far, in arrival order.</summary>
    public IReadOnlyList<SettingChangeAudit> Entries
    {
        get
        {
            lock (_gate)
                return [.. _entries];
        }
    }

    /// <summary>Appends one audit entry in arrival order.</summary>
    public Task AppendAsync(SettingChangeAudit change, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(change);
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
            _entries.Add(change);
        return Task.CompletedTask;
    }
}
