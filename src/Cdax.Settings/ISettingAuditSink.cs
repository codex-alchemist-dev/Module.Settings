using Cdax.Core;

namespace Cdax.Settings;

/// <summary>
/// One audit entry for a settings write attempt on a registered key. Accepted changes
/// write one entry; held (PendingApproval) and rejected attempts write one too, with that outcome. Unknown keys write none,
/// because there is no key to audit.
/// </summary>
/// <param name="Key">Setting name.</param>
/// <param name="Scope">Scope the write targeted.</param>
/// <param name="ScopeId">Scope id; empty for install.</param>
/// <param name="Actor">Who attempted the write, and for whom they acted.</param>
/// <param name="Outcome">Accepted, PendingApproval or Rejected.</param>
/// <param name="OldValueJson">Effective value before the write (the default when unset). Canonical JSON.</param>
/// <param name="NewValueJson">The proposed value: canonical JSON when it parsed, else the raw text.</param>
/// <param name="Reason">Why it was rejected or held; null when accepted.</param>
public sealed record SettingChangeAudit(
    string Key,
    SettingScope Scope,
    string ScopeId,
    PrincipalAction Actor,
    SettingWriteOutcome Outcome,
    string? OldValueJson,
    string NewValueJson,
    string? Reason);

/// <summary>Receives audit entries. A host's durable writer implements it; tests use <see cref="InMemorySettingAuditSink"/>.</summary>
public interface ISettingAuditSink
{
    /// <summary>Appends one audit entry. Throwing or cancelling fails the write it audits.</summary>
    Task AppendAsync(SettingChangeAudit change, CancellationToken cancellationToken = default);
}
