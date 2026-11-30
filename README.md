# Cdax.Settings

A typed, scoped settings registry for .NET. Settings are declared in code, stored outside the library, and every
write is checked against the key's type, validator, approval tier and the actor's roles before it is accepted.

- **Targets:** `net10.0` (LTS) and `net11.0` (stable). A `net12.0` preview build runs in CI as advisory.
- **Dependencies:** `Cdax.Core` (the shared `Principal` and `ScopeKind` types) and the base class library. Nothing else.
- **Licence:** AGPL-3.0-only (see `LICENSE`).

## What is in the package

| Type | Purpose |
|---|---|
| `SettingKey<T>` | A typed key with a default, an optional validator, and an optional approval rule. |
| `SettingDefinition` | The untyped base of every key (name, scope, who may change it, description). |
| `SettingRegistry` | The set of keys a build knows. Unknown names are rejected. `Combine` adds module contributions. |
| `ISettingContribution` | A module's list of keys, aggregated into a registry. |
| `SettingResolver` / `ScopeValue` / `SettingResolution<T>` | Resolves the effective value from ordered scope layers and reports which layer won. |
| `ISettingStore` | The storage contract: typed and untyped reads and writes. Implement it for your database. |
| `ISettingAuditSink`, `SettingChangeAudit` | Audit contract for every write attempt. `InMemorySettingAuditSink` is for tests. |
| `SettingActor`, `SettingRole`, `ApprovalTier`, `SettingWriteOutcome` | Who may change a key (a `Cdax.Core.Principal` plus roles) and what approval it needs. |
| `SettingScope`, `SettingScopeCatalogue` | Where a value applies. Built-in levels `Install`, `Tenant`, `User`; a host registers more. |

Scope levels are open. `Install`, `Tenant` and `User` are built in (they match `Cdax.Core.ScopeKind`, see
`SettingScope.From`). Install values use an empty scope id. A host adds its own level, say one narrower than a tenant,
with a `SettingScopeCatalogue`:

```csharp
var scopes = new SettingScopeCatalogue();
SettingScope project = scopes.Register("project", SettingScope.Tenant);   // install < tenant < project < user

var registry = new SettingRegistry([myKey], scopes);   // keys at unregistered levels are rejected
var effective = SettingResolver.Resolve(myKey, layers, scopes);   // sorts layers: most specific level wins
```

Actors and audit entries carry `Cdax.Core.Principal` and `PrincipalAction`, not free text:
`new SettingActor(Principal.User("dom"), SettingRole.Owner)`; use the `onBehalfOf` argument when a service acts for a person.

## Usage

### Declare keys and a registry

```csharp
using Cdax.Settings;

public static class AppSettings
{
    public static readonly SettingKey<int> RequestTimeoutSeconds = new(
        name: "app.http.timeout_seconds",
        defaultValue: 30,
        scope: SettingScope.Install,
        whoMayChange: SettingRole.Operator,
        description: "Seconds before an outgoing request is abandoned.",
        validate: v => v is >= 1 and <= 300 ? null : "must be between 1 and 300");

    public static readonly SettingKey<string> Theme = new(
        "app.ui.theme", "light", SettingScope.User, SettingRole.Owner, "Colour theme for this user.",
        validate: v => v is "light" or "dark" ? null : "must be light or dark");

    public static readonly SettingRegistry Registry = new([RequestTimeoutSeconds, Theme]);
}
```

A key's default must pass its own validator. If it does not, the constructor throws, so the error appears at startup.

### Let a module add keys

```csharp
public sealed class BillingSettings : ISettingContribution
{
    public static readonly SettingKey<bool> AutoRenew = new(
        "billing.auto_renew", true, SettingScope.Tenant, SettingRole.Owner, "Renew plans automatically.");

    public IReadOnlyList<SettingDefinition> Settings { get; } = [AutoRenew];
}

// Built-in keys plus every module contribution. A name registered twice throws ArgumentException.
var registry = SettingRegistry.Combine(AppSettings.Registry.Definitions, [new BillingSettings()]);
```

### Check a proposed write

```csharp
var actor = new SettingActor(Principal.User("42"), SettingRole.Owner);
var outcome = AppSettings.RequestTimeoutSeconds.Evaluate(actor, JsonDocument.Parse("60").RootElement);

// outcome.Outcome is Accepted, PendingApproval or Rejected.
// outcome.ValueJson is the canonical JSON to store when the outcome is Accepted.
// outcome.Reason explains a rejection or a hold.
```

A key with `approvalTier: ApprovalTier.Tier2` and a `requiresApprovalFor` rule returns `PendingApproval` for values that
need an owner's approval. Nothing is stored until that approval is granted by your own code.

### Resolve the effective value

```csharp
// Ordered most specific first. The first layer that holds a value wins.
var layers = new[]
{
    new ScopeValue(SettingScope.User, "42", userValue),          // JsonElement? (null when unset)
    new ScopeValue(SettingScope.Tenant, "acme", tenantValue),
    new ScopeValue(SettingScope.Install, "", installValue),
};

SettingResolution<string> theme = SettingResolver.Resolve(AppSettings.Theme, layers);
// theme.Value is the effective value; theme.Scope and theme.ScopeId say which layer supplied it.
// theme.IsDefault is true when no layer held a value.
```

A stored value that is not valid for its key throws `InvalidSettingValueException`. Reads fail closed rather than
returning a bad value.

### Implement storage and audit

```csharp
public sealed class SqlSettingStore(ISettingAuditSink audit, SettingRegistry registry) : ISettingStore
{
    // Read the stored value, fall back to the default, and call key.Evaluate before each write.
    // Append a SettingChangeAudit for every accepted, held or rejected write, in the same transaction as the change.
}
```

For tests, `InMemorySettingAuditSink` keeps entries in order:

```csharp
var sink = new InMemorySettingAuditSink();
var who = new PrincipalAction(Principal.User("42"));
await sink.AppendAsync(new SettingChangeAudit("app.ui.theme", SettingScope.User, "42", who,
    SettingWriteOutcome.Accepted, OldValueJson: "\"light\"", NewValueJson: "\"dark\"", Reason: null));
```

## Build and test

```sh
git submodule update --init   # fetches external/Cdax.Core
dotnet build Cdax.Settings.slnx -c Release
dotnet test  Cdax.Settings.slnx -c Release
dotnet format Cdax.Settings.slnx --verify-no-changes
```

A host that mounts this repo sets `CdaxCorePath` in its own `Directory.Build.props`, so one `Cdax.Core` is used.
To build one target, pass `-p:TargetFrameworks=net10.0` or `-p:TargetFrameworks=net11.0`.

## Versioning

Plain SemVer. Version `0.1.0` is the first release. Breaking changes to public types bump the minor version while the
major version is 0.
