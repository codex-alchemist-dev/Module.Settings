namespace Cdax.Settings.Tests;

/// <summary>Pins the set of public types, so a type added or removed shows up as a deliberate change to this list.</summary>
public sealed class PublicApiSnapshotTests
{
    private static readonly string[] _expected =
    [
        "Cdax.Settings.ApprovalTier",
        "Cdax.Settings.ISettingAuditSink",
        "Cdax.Settings.ISettingContribution",
        "Cdax.Settings.ISettingStore",
        "Cdax.Settings.InMemorySettingAuditSink",
        "Cdax.Settings.InvalidSettingValueException",
        "Cdax.Settings.ScopeValue",
        "Cdax.Settings.SettingActor",
        "Cdax.Settings.SettingChangeAudit",
        "Cdax.Settings.SettingDefinition",
        "Cdax.Settings.SettingEvaluation",
        "Cdax.Settings.SettingJson",
        "Cdax.Settings.SettingKey`1",
        "Cdax.Settings.SettingRegistry",
        "Cdax.Settings.SettingResolution`1",
        "Cdax.Settings.SettingResolver",
        "Cdax.Settings.SettingRole",
        "Cdax.Settings.SettingScope",
        "Cdax.Settings.SettingScopeCatalogue",
        "Cdax.Settings.SettingWriteOutcome",
        "Cdax.Settings.SettingWriteResult",
    ];

    [Fact]
    public void Public_types_match_the_snapshot()
    {
        var actual = typeof(SettingKey<>).Assembly.GetExportedTypes().Select(t => t.FullName!).Order(StringComparer.Ordinal).ToArray();

        Assert.Equal(_expected, actual);
    }
}
