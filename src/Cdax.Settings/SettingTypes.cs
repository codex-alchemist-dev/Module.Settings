namespace Cdax.Settings;

/// <summary>Who may change a setting. Flags, so one actor can hold several roles. A host that needs finer gating checks the actor's principal kind itself.</summary>
[Flags]
public enum SettingRole
{
    /// <summary>No role. An actor with no roles can change nothing.</summary>
    None = 0,

    /// <summary>The install's operator, through the setup wizard or advanced settings.</summary>
    Operator = 1,

    /// <summary>The owner of the install, who may also approve held changes.</summary>
    Owner = 2,
}

/// <summary>Approval a change needs before it applies. The registry uses Tier 2 only.</summary>
public enum ApprovalTier
{
    /// <summary>No approval needed; the change applies as soon as it is valid.</summary>
    None = 0,

    /// <summary>Owner approval. The change is held, not applied, until it is granted.</summary>
    Tier2 = 2,
}

/// <summary>Result of one write attempt.</summary>
public enum SettingWriteOutcome
{
    /// <summary>The value was stored (or was already stored, which is a no-op).</summary>
    Accepted,

    /// <summary>The value is valid but needs approval; nothing was stored.</summary>
    PendingApproval,

    /// <summary>Unknown key, wrong type, invalid value, floor breach, or the actor may not change the key.</summary>
    Rejected,
}
