using System.Text.Json;

namespace Cdax.Settings.Tests;

/// <summary>Resolution order, defaults, and fail-closed reads for stored layers.</summary>
public sealed class SettingResolverTests
{
    private static readonly SettingKey<int> _limit = new("quota.limit", 10, SettingScope.Install, SettingRole.Operator, "Limit.", validate: v => v >= 0 ? null : "negative");

    [Fact]
    public void Most_specific_layer_with_a_value_wins()
    {
        var layers = new[]
        {
            new ScopeValue(SettingScope.User, "u1", Json("3")),
            new ScopeValue(SettingScope.Tenant, "t1", Json("20")),
            new ScopeValue(SettingScope.Install, "", Json("50")),
        };

        var resolved = SettingResolver.Resolve(_limit, layers);

        Assert.Equal(3, resolved.Value);
        Assert.Equal(SettingScope.User, resolved.Scope);
        Assert.Equal("u1", resolved.ScopeId);
        Assert.False(resolved.IsDefault);
    }

    [Fact]
    public void Unset_layers_are_skipped_until_one_holds_a_value()
    {
        var layers = new[]
        {
            new ScopeValue(SettingScope.User, "u1", null),
            new ScopeValue(SettingScope.Tenant, "t1", Json("20")),
        };

        var resolved = SettingResolver.Resolve(_limit, layers);

        Assert.Equal(20, resolved.Value);
        Assert.Equal(SettingScope.Tenant, resolved.Scope);
    }

    [Fact]
    public void No_layer_with_a_value_returns_the_default()
    {
        var resolved = SettingResolver.Resolve(_limit, [new ScopeValue(SettingScope.Install, "", null)]);

        Assert.Equal(10, resolved.Value);
        Assert.True(resolved.IsDefault);
        Assert.Null(resolved.Scope);
        Assert.Null(resolved.ScopeId);
    }

    [Fact]
    public void Empty_layers_return_the_default()
    {
        var resolved = SettingResolver.Resolve(_limit, []);

        Assert.True(resolved.IsDefault);
        Assert.Equal(10, resolved.Value);
    }

    [Fact]
    public void Invalid_stored_value_fails_closed()
    {
        var layers = new[] { new ScopeValue(SettingScope.Install, "", Json("-1")) };

        var ex = Assert.Throws<InvalidSettingValueException>(() => SettingResolver.Resolve(_limit, layers));
        Assert.Equal("quota.limit", ex.Key);
    }

    [Fact]
    public void Null_arguments_are_rejected()
    {
        Assert.Throws<ArgumentNullException>(() => SettingResolver.Resolve<int>(null!, []));
        Assert.Throws<ArgumentNullException>(() => SettingResolver.Resolve(_limit, null!));
    }

    private static JsonElement Json(string text)
    {
        using var doc = JsonDocument.Parse(text);
        return doc.RootElement.Clone();
    }
}
