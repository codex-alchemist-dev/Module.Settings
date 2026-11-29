namespace Cdax.Settings;

/// <summary>
/// The set of settings a build knows. Unknown keys are rejected, so a stored row without a key here is never read.
/// Products combine their own built-in keys with module contributions through <see cref="Combine"/>.
/// </summary>
public sealed class SettingRegistry
{
    private readonly Dictionary<string, SettingDefinition> _byName = new(StringComparer.Ordinal);

    /// <summary>Builds a registry. A name registered twice throws <see cref="ArgumentException"/>.</summary>
    public SettingRegistry(IEnumerable<SettingDefinition> definitions)
    {
        ArgumentNullException.ThrowIfNull(definitions);
        foreach (var definition in definitions)
        {
            ArgumentNullException.ThrowIfNull(definition);
            if (!_byName.TryAdd(definition.Name, definition))
                throw new ArgumentException($"Setting '{definition.Name}' is registered twice.", nameof(definitions));
        }
    }

    /// <summary>
    /// The built-in keys plus every module contribution, in that order. A contributed name that repeats a built-in or
    /// another contribution is rejected, as a duplicate in the constructor.
    /// </summary>
    public static SettingRegistry Combine(IEnumerable<SettingDefinition> builtIn, IEnumerable<ISettingContribution> contributions)
    {
        ArgumentNullException.ThrowIfNull(builtIn);
        ArgumentNullException.ThrowIfNull(contributions);
        return new(builtIn.Concat(contributions.SelectMany(c => c.Settings)));
    }

    /// <summary>Every registered key, in no guaranteed order.</summary>
    public IReadOnlyCollection<SettingDefinition> Definitions => _byName.Values;

    /// <summary>Looks up a key by its name. Returns false when the name is not registered.</summary>
    public bool TryGet(string name, out SettingDefinition? definition)
    {
        ArgumentNullException.ThrowIfNull(name);
        return _byName.TryGetValue(name, out definition);
    }

    /// <summary>True when this exact key object is registered (same name and same instance).</summary>
    public bool Contains(SettingDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        return _byName.TryGetValue(definition.Name, out var registered) && ReferenceEquals(registered, definition);
    }
}
