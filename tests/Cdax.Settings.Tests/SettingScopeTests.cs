using System.Text.Json;
using Cdax.Core;

namespace Cdax.Settings.Tests;

/// <summary>Scope levels: built-ins, host-registered levels, ordering, and most-specific-wins resolution.</summary>
public sealed class SettingScopeTests
{
    private static readonly SettingKey<int> _limit = new("quota.limit", 10, SettingScope.Install, SettingRole.Operator, "Limit.");

    [Fact]
    public void Built_in_levels_are_ordered_install_tenant_user_and_match_core_scope_kinds()
    {
        var catalogue = new SettingScopeCatalogue();

        Assert.Equal([SettingScope.Install, SettingScope.Tenant, SettingScope.User], catalogue.Levels);
        Assert.Equal(SettingScope.Install, SettingScope.From(ScopeKind.Install));
        Assert.Equal(SettingScope.Tenant, SettingScope.From(ScopeKind.Tenant));
        Assert.Equal(SettingScope.User, SettingScope.From(ScopeKind.User));
        Assert.Equal(SettingScope.Install, default(SettingScope));
    }

    [Fact]
    public void A_registered_level_sits_directly_below_the_level_it_is_narrower_than()
    {
        var catalogue = new SettingScopeCatalogue();

        var project = catalogue.Register("project", SettingScope.Tenant);
        var unit = catalogue.Register("unit", project);

        Assert.Equal([SettingScope.Install, SettingScope.Tenant, project, unit, SettingScope.User], catalogue.Levels);
        Assert.Equal(2, catalogue.Specificity(project));
        Assert.Equal(4, catalogue.Specificity(SettingScope.User));
        Assert.True(catalogue.Contains(unit));
    }

    [Fact]
    public void Register_rejects_bad_duplicate_and_unknown_levels()
    {
        var catalogue = new SettingScopeCatalogue();

        Assert.Throws<FormatException>(() => catalogue.Register("Not Valid", SettingScope.Tenant));
        Assert.Throws<ArgumentException>(() => catalogue.Register("tenant", SettingScope.Install));
        Assert.Throws<ArgumentException>(() => catalogue.Register("x", SettingScope.Parse("unregistered")));
        Assert.Throws<ArgumentException>(() => catalogue.Specificity(SettingScope.Parse("unregistered")));
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("Install", false)]
    [InlineData("1abc", false)]
    [InlineData("a-b", false)]
    [InlineData("a_b2", true)]
    public void Names_are_lowercase_snake_text(string name, bool valid)
    {
        Assert.Equal(valid, SettingScope.TryParse(name, out _));
    }

    [Fact]
    public void Resolver_with_a_catalogue_orders_layers_so_the_most_specific_level_wins()
    {
        var catalogue = new SettingScopeCatalogue();
        var project = catalogue.Register("project", SettingScope.Tenant);

        // Deliberately given widest first: the catalogue overload sorts, the plain overload trusts the caller.
        var layers = new[]
        {
            new ScopeValue(SettingScope.Install, "", Json("1")),
            new ScopeValue(SettingScope.Tenant, "t1", Json("2")),
            new ScopeValue(project, "p1", Json("3")),
        };

        var resolved = SettingResolver.Resolve(_limit, layers, catalogue);

        Assert.Equal(3, resolved.Value);
        Assert.Equal(project, resolved.Scope);
        Assert.Equal("p1", resolved.ScopeId);
        Assert.Equal(1, SettingResolver.Resolve(_limit, layers).Value);
    }

    [Fact]
    public void Resolver_with_a_catalogue_falls_back_through_unset_levels_and_rejects_unknown_ones()
    {
        var catalogue = new SettingScopeCatalogue();
        var project = catalogue.Register("project", SettingScope.Tenant);
        var layers = new[]
        {
            new ScopeValue(project, "p1", null),
            new ScopeValue(SettingScope.Tenant, "t1", Json("7")),
        };

        Assert.Equal(7, SettingResolver.Resolve(_limit, layers, catalogue).Value);
        Assert.Throws<ArgumentException>(() => SettingResolver.Resolve(_limit, layers, new SettingScopeCatalogue()));
    }

    [Fact]
    public void Invalid_stored_value_in_the_most_specific_level_fails_closed()
    {
        var floor = new SettingKey<int>("quota.floor", 5, SettingScope.Install, SettingRole.Operator, "Floor.", validate: v => v >= 1 ? null : "below floor");
        var catalogue = new SettingScopeCatalogue();
        var project = catalogue.Register("project", SettingScope.Tenant);
        var layers = new[]
        {
            new ScopeValue(SettingScope.Install, "", Json("5")),
            new ScopeValue(project, "p1", Json("0")),
        };

        Assert.Throws<InvalidSettingValueException>(() => SettingResolver.Resolve(floor, layers, catalogue));
    }

    [Fact]
    public void Registry_accepts_keys_at_registered_levels_only()
    {
        var catalogue = new SettingScopeCatalogue();
        var project = catalogue.Register("project", SettingScope.Tenant);
        var projectKey = new SettingKey<bool>("feature.on", false, project, SettingRole.Owner, "On.");

        Assert.Throws<ArgumentException>(() => new SettingRegistry([projectKey]));
        var registry = new SettingRegistry([projectKey], catalogue);

        Assert.True(registry.Contains(projectKey));
        Assert.Same(catalogue, registry.Scopes);
        Assert.Throws<ArgumentException>(() => SettingRegistry.Combine([projectKey], []));
        Assert.True(SettingRegistry.Combine([projectKey], [], catalogue).Contains(projectKey));
    }

    [Fact]
    public void Actor_action_carries_the_principal_and_who_it_acts_for()
    {
        var self = new SettingActor(Principal.User("dom"), SettingRole.Owner);
        var onBehalf = new SettingActor(Principal.Service("wizard"), SettingRole.Operator, Principal.User("dom"));

        Assert.Equal("user:dom", self.Action.ToString());
        Assert.Equal("service:wizard on behalf of user:dom", onBehalf.Action.ToString());
    }

    [Fact]
    public async Task Audit_entry_records_the_principal_action()
    {
        var sink = new InMemorySettingAuditSink();
        var actor = new SettingActor(Principal.Service("wizard"), SettingRole.Operator, Principal.User("dom"));

        await sink.AppendAsync(new SettingChangeAudit("quota.limit", SettingScope.Install, "", actor.Action, SettingWriteOutcome.Accepted, "10", "20", null), TestContext.Current.CancellationToken);

        Assert.Equal(actor.Action, Assert.Single(sink.Entries).Actor);
    }

    private static JsonElement Json(string text)
    {
        using var doc = JsonDocument.Parse(text);
        return doc.RootElement.Clone();
    }
}
