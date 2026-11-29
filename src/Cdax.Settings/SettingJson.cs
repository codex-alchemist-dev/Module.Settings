using System.Text.Json;
using System.Text.Json.Serialization;

namespace Cdax.Settings;

/// <summary>Wire form of setting values: enums are snake_case names (<c>windows_service</c>), and integers never accept names.</summary>
public static class SettingJson
{
    /// <summary>The JSON options that define the wire form of every setting value.</summary>
    public static readonly JsonSerializerOptions Options = new()
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false) },
    };
}
