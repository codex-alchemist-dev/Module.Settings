# Module.Settings (Cdax.Settings)

Typed, scoped settings registry for .NET. Keys are declared in code, values are stored elsewhere, and every write is
checked against the key's type, validator, approval tier and the actor's roles before it is accepted.

- `Cdax.Settings`: `SettingKey<T>`, `SettingDefinition`, `SettingRegistry` (with `Combine` for module contributions),
  `ISettingStore`, `ISettingAuditSink` and an in-memory audit sink. No database dependency.
- A storage provider (for example Postgres) and any floors beyond the key's own validator are implemented by the host.

Build and test:

    dotnet build Cdax.Settings.slnx -c Release
    dotnet test Cdax.Settings.slnx -c Release
    dotnet format Cdax.Settings.slnx --verify-no-changes

Licence: AGPL-3.0-only (see LICENSE).
