using System.Text.Json;

namespace Cdax.Settings.Tests;

/// <summary>Small public members not covered by the behaviour tests: actor roles, key metadata, and reads.</summary>
public sealed class PublicSurfaceTests
{
    [Fact]
    public void Actor_has_checks_each_role_flag()
    {
        var actor = new SettingActor("a", SettingRole.Operator | SettingRole.Owner);

        Assert.True(actor.Has(SettingRole.Operator));
        Assert.True(actor.Has(SettingRole.Owner));
        Assert.False(actor.Has(SettingRole.Agent));
        Assert.False(new SettingActor("none", SettingRole.None).Has(SettingRole.Operator));
    }

    [Fact]
    public void Key_exposes_name_scope_role_description_and_type()
    {
        var key = new SettingKey<bool>("app.flag", true, SettingScope.Tenant, SettingRole.Owner, "A flag.");

        Assert.Equal("app.flag", key.Name);
        Assert.Equal(SettingScope.Tenant, key.Scope);
        Assert.Equal(SettingRole.Owner, key.WhoMayChange);
        Assert.Equal(ApprovalTier.None, key.ApprovalTier);
        Assert.Equal("A flag.", key.Description);
        Assert.Equal(typeof(bool), key.ValueType);
        Assert.Equal("true", key.DefaultValueJson);
        Assert.True(key.Default);
    }

    [Fact]
    public void Read_returns_a_valid_stored_value()
    {
        var key = new SettingKey<string>("app.name", "default", SettingScope.Install, SettingRole.Operator, "Name.");

        Assert.Equal("stored", key.Read(Json("\"stored\"")));
    }

    [Fact]
    public void CheckValue_returns_null_when_valid_and_the_reason_otherwise()
    {
        var key = new SettingKey<int>("app.n", 1, SettingScope.Install, SettingRole.Operator, "N.", validate: v => v > 0 ? null : "positive only");

        Assert.Null(key.CheckValue(Json("5")));
        Assert.Equal("positive only", key.CheckValue(Json("0")));
        Assert.NotNull(key.CheckValue(Json("\"text\"")));
    }

    [Fact]
    public void Enum_keys_use_snake_case_wire_names()
    {
        var key = new SettingKey<SettingScope>("app.scope", SettingScope.Install, SettingScope.Install, SettingRole.Operator, "Scope.");

        Assert.Equal("\"install\"", key.DefaultValueJson);
        Assert.Equal(SettingScope.Tenant, key.Read(Json("\"tenant\"")));
    }

    [Fact]
    public void Scope_enum_covers_tenant_and_user()
    {
        Assert.True(Enum.IsDefined(SettingScope.Tenant));
        Assert.True(Enum.IsDefined(SettingScope.User));
    }

    [Fact]
    public void Options_serialise_with_snake_case_enum_names()
    {
        var text = JsonSerializer.Serialize(SettingRole.Operator, SettingJson.Options);

        Assert.Equal("\"operator\"", text);
    }

    private static JsonElement Json(string text)
    {
        using var doc = JsonDocument.Parse(text);
        return doc.RootElement.Clone();
    }
}
