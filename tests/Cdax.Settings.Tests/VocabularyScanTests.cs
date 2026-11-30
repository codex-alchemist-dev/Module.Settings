using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Cdax.Settings.Tests;

/// <summary>
/// Portability rule P-01: public names and XML docs carry no consumer vocabulary. The scan covers the names of every
/// public type and member and the whole documentation file, as whole words, case-insensitively.
/// </summary>
public sealed partial class VocabularyScanTests
{
    /// <summary>The forbidden terms. Add a term here when a new consumer name must stay out of the library.</summary>
    private static readonly string[] _forbidden = ["bazaar", "agent", "soul", "kanban", "gc", "codex", "alchemist"];

    /// <summary>Allowed exceptions, as exact (case-insensitive) matched words with the reason. Empty: nothing needs one.</summary>
    private static readonly Dictionary<string, string> _allowList = new(StringComparer.OrdinalIgnoreCase);

    [Fact]
    public void Public_names_contain_no_consumer_vocabulary()
    {
        var assembly = typeof(SettingKey<>).Assembly;
        var names = new List<string>();
        foreach (var type in assembly.GetExportedTypes())
        {
            names.Add(type.FullName ?? type.Name);
            foreach (var member in type.GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                names.Add(type.Name + "." + member.Name);
        }

        Assert.Empty(Violations(names));
    }

    [Fact]
    public void Xml_documentation_contains_no_consumer_vocabulary()
    {
        var path = Path.ChangeExtension(typeof(SettingKey<>).Assembly.Location, ".xml");
        Assert.True(File.Exists(path), $"Documentation file missing: {path}");
        var text = string.Concat(XDocument.Load(path).Descendants("member").Select(m => m.Value + " " + (string?)m.Attribute("name")));

        Assert.Empty(Violations([text]));
    }

    [Fact]
    public void Scan_catches_a_forbidden_word()
    {
        Assert.NotEmpty(Violations(["An Agent acts for the Bazaar"]));
        Assert.Empty(Violations(["Manager of agency gcc"]));
    }

    private static IEnumerable<string> Violations(IEnumerable<string> texts)
    {
        foreach (var text in texts)
        {
            // Split CamelCase and punctuation so SettingAgentRole is seen as three words.
            var words = WordPattern().Matches(text).Select(m => m.Value);
            foreach (var word in words)
            {
                if (_forbidden.Contains(word, StringComparer.OrdinalIgnoreCase) && !_allowList.ContainsKey(word))
                    yield return $"'{word}' in: {(text.Length > 80 ? text[..80] : text)}";
            }
        }
    }

    [GeneratedRegex("[A-Z]+(?![a-z])|[A-Z]?[a-z]+|[0-9]+")]
    private static partial Regex WordPattern();
}
