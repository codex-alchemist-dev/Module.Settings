namespace Cdax.Settings;

/// <summary>
/// The ordered set of scope levels a host knows, widest first. A new catalogue holds the built-in levels
/// <see cref="SettingScope.Install"/>, <see cref="SettingScope.Tenant"/> and <see cref="SettingScope.User"/>. A host
/// adds its own levels with <see cref="Register"/> and says where each sits; the settings resolver then picks the
/// most specific layer first.
/// </summary>
public sealed class SettingScopeCatalogue
{
    private readonly Lock _gate = new();
    private readonly List<SettingScope> _levels = [SettingScope.Install, SettingScope.Tenant, SettingScope.User];

    /// <summary>The levels from widest to narrowest, as a snapshot.</summary>
    public IReadOnlyList<SettingScope> Levels
    {
        get
        {
            lock (_gate)
                return [.. _levels];
        }
    }

    /// <summary>
    /// Adds a level that is more specific than <paramref name="widerLevel"/> and less specific than whatever level
    /// followed it. Throws when the name is invalid or already registered, or when <paramref name="widerLevel"/> is not registered.
    /// </summary>
    /// <param name="name">The new level name (lowercase letters, digits, underscores).</param>
    /// <param name="widerLevel">The registered level the new one is narrower than.</param>
    public SettingScope Register(string name, SettingScope widerLevel)
    {
        var scope = SettingScope.Parse(name);
        lock (_gate)
        {
            if (_levels.Contains(scope))
                throw new ArgumentException($"Scope '{name}' is already registered.", nameof(name));
            var at = _levels.IndexOf(widerLevel);
            if (at < 0)
                throw new ArgumentException($"Scope '{widerLevel}' is not registered.", nameof(widerLevel));
            _levels.Insert(at + 1, scope);
            return scope;
        }
    }

    /// <summary>True when the level is registered.</summary>
    public bool Contains(SettingScope scope)
    {
        lock (_gate)
            return _levels.Contains(scope);
    }

    /// <summary>The specificity of a level: 0 for the widest, higher for narrower. Throws when it is not registered.</summary>
    public int Specificity(SettingScope scope)
    {
        lock (_gate)
        {
            var at = _levels.IndexOf(scope);
            return at >= 0 ? at : throw new ArgumentException($"Scope '{scope}' is not registered.", nameof(scope));
        }
    }
}
