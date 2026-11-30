using System.Text.Json;

namespace Cdax.Settings;

/// <summary>
/// One layer of stored values for a key, at one scope. A <see langword="null"/> <see cref="Value"/> means the key is
/// unset at that scope, so the next layer is consulted.
/// </summary>
/// <param name="Scope">The scope this layer belongs to.</param>
/// <param name="ScopeId">The scope id; empty for <see cref="SettingScope.Install"/>.</param>
/// <param name="Value">The stored JSON value at this scope, or <see langword="null"/> when unset.</param>
public sealed record ScopeValue(SettingScope Scope, string ScopeId, JsonElement? Value);

/// <summary>
/// The effective value of a key, and the layer that supplied it.
/// </summary>
/// <typeparam name="T">The CLR type of the key.</typeparam>
/// <param name="Value">The effective value.</param>
/// <param name="Scope">The scope that supplied the value, or <see langword="null"/> when the default was used.</param>
/// <param name="ScopeId">The scope id of that layer, or <see langword="null"/> when the default was used.</param>
public sealed record SettingResolution<T>(T Value, SettingScope? Scope, string? ScopeId)
{
    /// <summary>True when no layer held a value and the key's default is the effective value.</summary>
    public bool IsDefault => Scope is null;
}

/// <summary>
/// Resolves the effective value of a key from ordered layers. Pure logic: the caller reads the layers from storage.
/// </summary>
public static class SettingResolver
{
    /// <summary>
    /// Returns the value of the first layer that holds one, most specific first. A stored value that is not valid for
    /// the key throws <see cref="InvalidSettingValueException"/> (reads fail closed). When no layer holds a value, the
    /// key's default is returned with <see cref="SettingResolution{T}.IsDefault"/> set.
    /// </summary>
    /// <typeparam name="T">The CLR type of the key.</typeparam>
    /// <param name="key">The key to resolve.</param>
    /// <param name="layers">Layers ordered from the most specific scope to the least specific.</param>
    public static SettingResolution<T> Resolve<T>(SettingKey<T> key, IEnumerable<ScopeValue> layers)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(layers);

        foreach (var layer in layers)
        {
            if (layer.Value is not { } stored)
                continue;
            return new SettingResolution<T>(key.Read(stored), layer.Scope, layer.ScopeId);
        }

        return new SettingResolution<T>(key.Default, null, null);
    }

    /// <summary>
    /// Like <see cref="Resolve{T}(SettingKey{T}, IEnumerable{ScopeValue})"/>, but orders the layers itself: the layer at
    /// the most specific level in <paramref name="catalogue"/> wins, and layers at the same level keep the caller's order.
    /// A layer whose level is not in the catalogue throws <see cref="ArgumentException"/>.
    /// </summary>
    /// <typeparam name="T">The CLR type of the key.</typeparam>
    /// <param name="key">The key to resolve.</param>
    /// <param name="layers">Layers in any order.</param>
    /// <param name="catalogue">The levels the host knows, with their order.</param>
    public static SettingResolution<T> Resolve<T>(SettingKey<T> key, IEnumerable<ScopeValue> layers, SettingScopeCatalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(layers);
        ArgumentNullException.ThrowIfNull(catalogue);

        var ordered = layers
            .Select(layer => (Layer: layer, Rank: catalogue.Specificity(layer.Scope)))
            .OrderByDescending(item => item.Rank)
            .Select(item => item.Layer);
        return Resolve(key, ordered);
    }
}
