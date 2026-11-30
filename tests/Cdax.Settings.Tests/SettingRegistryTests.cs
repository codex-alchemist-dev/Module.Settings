using System.Text.Json;

using Cdax.Core;

namespace Cdax.Settings.Tests;

/// <summary>Registry construction, lookup, module contributions, and the audit sink contract.</summary>
public sealed class SettingRegistryTests
{
    private static readonly SettingActor _operator = new(Principal.User("operator-test"), SettingRole.Operator);

    private static SettingKey<int> Port(string name = "net.port") =>
        new(name, 8080, SettingScope.Install, SettingRole.Operator, "Port.", validate: v => v is >= 0 and <= 65535 ? null : "out of range");

    [Fact]
    public void Constructor_rejects_a_name_registered_twice()
    {
        var ex = Assert.Throws<ArgumentException>(() => new SettingRegistry([Port(), Port()]));
        Assert.Contains("registered twice", ex.Message);
    }

    [Fact]
    public void Combine_keeps_built_in_then_contributions_and_rejects_a_repeat()
    {
        var builtIn = new[] { Port("net.port") };
        var contribution = new Contribution([Port("net.other")]);

        var registry = SettingRegistry.Combine(builtIn, [contribution]);
        Assert.Equal(["net.other", "net.port"], registry.Definitions.Select(d => d.Name).Order(StringComparer.Ordinal));

        var clash = new Contribution([Port("net.port")]);
        Assert.Throws<ArgumentException>(() => SettingRegistry.Combine(builtIn, [clash]));
    }

    [Fact]
    public void TryGet_finds_by_name_and_Contains_needs_the_same_instance()
    {
        var key = Port();
        var registry = new SettingRegistry([key]);

        Assert.True(registry.TryGet("net.port", out var found));
        Assert.Same(key, found);
        Assert.True(registry.Contains(key));
        Assert.False(registry.Contains(Port()));
        Assert.False(registry.TryGet("net.missing", out _));
    }

    [Fact]
    public void Key_with_an_invalid_default_fails_at_declaration()
    {
        Assert.Throws<ArgumentException>(() => new SettingKey<int>("net.bad", -1, SettingScope.Install, SettingRole.Operator, "Bad.", validate: v => v < 0 ? "negative" : null));
    }

    [Fact]
    public void Evaluate_accepts_a_valid_write_from_an_allowed_actor()
    {
        var result = Port().Evaluate(_operator, Json("9000"));
        Assert.Equal(SettingWriteOutcome.Accepted, result.Outcome);
        Assert.Equal("9000", result.ValueJson);
    }

    [Fact]
    public void Evaluate_rejects_a_wrong_actor_wrong_type_and_failed_validator()
    {
        var key = Port();
        Assert.Equal(SettingWriteOutcome.Rejected, key.Evaluate(new SettingActor(Principal.Agent("x"), SettingRole.None), Json("9000")).Outcome);
        Assert.Equal(SettingWriteOutcome.Rejected, key.Evaluate(_operator, Json("\"nine\"")).Outcome);
        Assert.Equal(SettingWriteOutcome.Rejected, key.Evaluate(_operator, Json("70000")).Outcome);
    }

    [Fact]
    public void Evaluate_holds_a_write_that_needs_approval()
    {
        var key = new SettingKey<int>(
            "net.exposed",
            0,
            SettingScope.Install,
            SettingRole.Operator,
            "Exposed.",
            ApprovalTier.Tier2,
            requiresApprovalFor: v => v > 0);

        Assert.Equal(SettingWriteOutcome.Accepted, key.Evaluate(_operator, Json("0")).Outcome);

        var held = key.Evaluate(_operator, Json("1"));
        Assert.Equal(SettingWriteOutcome.PendingApproval, held.Outcome);
        Assert.Equal(ApprovalTier.Tier2, held.ApprovalTier);
    }

    [Fact]
    public async Task InMemoryAuditSink_keeps_entries_in_arrival_order()
    {
        var sink = new InMemorySettingAuditSink();
        var first = new SettingChangeAudit("net.port", SettingScope.Install, "", new PrincipalAction(Principal.User("operator-test")), SettingWriteOutcome.Accepted, "8080", "9000", null);
        var second = new SettingChangeAudit("net.port", SettingScope.Install, "", new PrincipalAction(Principal.User("operator-test")), SettingWriteOutcome.Rejected, "9000", "70000", "out of range");

        await sink.AppendAsync(first, TestContext.Current.CancellationToken);
        await sink.AppendAsync(second, TestContext.Current.CancellationToken);

        Assert.Equal([first, second], sink.Entries);
    }

    private static JsonElement Json(string text)
    {
        using var doc = JsonDocument.Parse(text);
        return doc.RootElement.Clone();
    }

    private sealed class Contribution(IReadOnlyList<SettingDefinition> settings) : ISettingContribution
    {
        public IReadOnlyList<SettingDefinition> Settings { get; } = settings;
    }
}
