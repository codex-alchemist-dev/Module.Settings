using Cdax.Core;

namespace Cdax.Settings;

/// <summary>Who is trying to change a setting: a principal, the roles it holds, and optionally who it acts for.</summary>
/// <param name="Principal">The principal that makes the change.</param>
/// <param name="Roles">The roles the principal holds for this change.</param>
/// <param name="OnBehalfOf">The principal being acted for, or null when the principal acts for itself.</param>
public sealed record SettingActor(Principal Principal, SettingRole Roles, Principal? OnBehalfOf = null)
{
    /// <summary>The principal and, when set, who it acts for. This is what the audit entry records.</summary>
    public PrincipalAction Action => new(Principal, OnBehalfOf);

    /// <summary>True when the actor holds at least one of <paramref name="role"/>'s flags.</summary>
    public bool Has(SettingRole role) => (Roles & role) != SettingRole.None;
}
