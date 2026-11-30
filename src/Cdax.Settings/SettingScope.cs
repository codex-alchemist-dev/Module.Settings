using System.Diagnostics.CodeAnalysis;
using Cdax.Core;

namespace Cdax.Settings;

/// <summary>
/// Where a setting value applies: a level name such as <c>install</c>, <c>tenant</c> or <c>user</c>. The three built-in
/// levels match <see cref="ScopeKind"/>. A host adds its own levels (for example a sub-unit narrower than a tenant)
/// through <see cref="SettingScopeCatalogue.Register"/>, which also fixes where the new level sits in the order.
/// </summary>
/// <remarks>
/// The name is lowercase letters, digits and underscores, starting with a letter. The default value is
/// <see cref="Install"/>. Equality is by name; the specificity order lives in the <see cref="SettingScopeCatalogue"/>.
/// </remarks>
public readonly struct SettingScope : IEquatable<SettingScope>
{
    private const int _maxNameLength = 64;
    private readonly string? _name;

    private SettingScope(string name) => _name = name;

    /// <summary>The level name, for example <c>tenant</c>.</summary>
    public string Name => _name ?? "install";

    /// <summary>The whole installation. Values at this level carry an empty scope id.</summary>
    public static SettingScope Install { get; } = new("install");

    /// <summary>A tenant of a multi-tenant installation. The scope id names the tenant.</summary>
    public static SettingScope Tenant { get; } = new("tenant");

    /// <summary>One user. The scope id names the user.</summary>
    public static SettingScope User { get; } = new("user");

    /// <summary>The built-in level that matches a <see cref="ScopeKind"/>.</summary>
    public static SettingScope From(ScopeKind kind) => kind switch
    {
        ScopeKind.Install => Install,
        ScopeKind.Tenant => Tenant,
        ScopeKind.User => User,
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    /// <summary>Creates a level value from a name. Throws <see cref="FormatException"/> when the name is not valid. This does not register the level; use <see cref="SettingScopeCatalogue.Register"/>.</summary>
    public static SettingScope Parse(string name) =>
        TryParse(name, out var scope) ? scope : throw new FormatException($"'{name}' is not a valid setting scope name.");

    /// <summary>Creates a level value from a name; false when the name is not valid.</summary>
    public static bool TryParse(string? name, out SettingScope scope)
    {
        scope = default;
        if (!IsValidName(name))
            return false;
        scope = name switch
        {
            "install" => Install,
            "tenant" => Tenant,
            "user" => User,
            _ => new SettingScope(name),
        };
        return true;
    }

    /// <summary>True when <paramref name="name"/> is a valid level name.</summary>
    public static bool IsValidName([NotNullWhen(true)] string? name)
    {
        if (string.IsNullOrEmpty(name) || name.Length > _maxNameLength || name[0] is < 'a' or > 'z')
            return false;
        foreach (var c in name)
        {
            if (c is not ((>= 'a' and <= 'z') or (>= '0' and <= '9') or '_'))
                return false;
        }

        return true;
    }

    /// <inheritdoc />
    public bool Equals(SettingScope other) => string.Equals(Name, other.Name, StringComparison.Ordinal);

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is SettingScope other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Name);

    /// <summary>The level name.</summary>
    public override string ToString() => Name;

    /// <summary>Equality operator.</summary>
    public static bool operator ==(SettingScope left, SettingScope right) => left.Equals(right);

    /// <summary>Inequality operator.</summary>
    public static bool operator !=(SettingScope left, SettingScope right) => !left.Equals(right);
}
