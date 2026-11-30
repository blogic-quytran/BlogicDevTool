using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace BLogicDevTool;

/// <summary>Outcome of an appSettings patch, including post-write verification.</summary>
public sealed class AppSettingsPatchResult
{
    public string? Error { get; set; }
    public string? BackupPath { get; set; }

    /// <summary>True when the file was rewritten (false when it already held the values).</summary>
    public bool Changed { get; set; }

    public Dictionary<string, string?> OldValues { get; } = new(StringComparer.OrdinalIgnoreCase);

    public bool Success => Error == null;
}

/// <summary>Reads and rewrites &lt;appSettings&gt; values of a Web.config without reformatting the file.</summary>
/// <remarks>Same rules as <see cref="WebConfigConnStrings"/>: the write is anchored to the &lt;add key&gt;
/// elements in the raw text, the encoding/BOM is kept, a backup is made and the result is re-read.</remarks>
public static class WebConfigAppSettings
{
    private static readonly Regex SectionRx = new(
        @"(<appSettings\b[^>]*>)(.*?)(</appSettings\s*>)",
        RegexOptions.IgnoreCase | RegexOptions.Singleline);

    // Comments are matched too so that a commented-out <add key> is never rewritten.
    private static readonly Regex AddOrCommentRx = new(
        @"<!--.*?-->|<add\s[^>]*?/?>",
        RegexOptions.IgnoreCase | RegexOptions.Singleline);

    private static readonly Regex ValueRx = new(
        @"(\bvalue\s*=\s*)([""'])(.*?)\2",
        RegexOptions.IgnoreCase | RegexOptions.Singleline);

    /// <summary>Values of the given keys; null for a key the file does not have.</summary>
    /// <remarks>A duplicated key resolves to its last entry, as ASP.NET reads it.</remarks>
    public static Dictionary<string, string?> Read(string configPath, IEnumerable<string> keys)
    {
        var result = keys.ToDictionary(k => k, _ => (string?)null, StringComparer.OrdinalIgnoreCase);
        var doc = XDocument.Load(configPath);
        var section = doc.Root?.Elements().FirstOrDefault(e => e.Name.LocalName == "appSettings");
        if (section == null) return result;

        foreach (var add in section.Elements().Where(e => e.Name.LocalName == "add"))
        {
            var key = (string?)add.Attribute("key");
            if (key != null && result.ContainsKey(key))
                result[key] = (string?)add.Attribute("value") ?? "";
        }
        return result;
    }

    /// <summary>Sets existing keys to new values. A missing key is an error: keys are never invented.</summary>
    public static AppSettingsPatchResult Patch(string configPath, IReadOnlyDictionary<string, string> values, bool makeBackup)
    {
        var result = new AppSettingsPatchResult();
        if (!File.Exists(configPath))
        {
            result.Error = $"Web.config not found: {configPath}";
            return result;
        }

        Dictionary<string, string?> before;
        try { before = Read(configPath, values.Keys); }
        catch (Exception ex)
        {
            result.Error = "Cannot parse config: " + ex.Message;
            return result;
        }
        foreach (var kv in before) result.OldValues[kv.Key] = kv.Value;

        var missing = before.Where(kv => kv.Value == null).Select(kv => kv.Key).ToList();
        if (missing.Count > 0)
        {
            result.Error = "appSettings has no key: " + string.Join(", ", missing);
            return result;
        }

        string text;
        System.Text.Encoding encoding;
        byte[] bom;
        string patched;
        try
        {
            (text, encoding, bom) = WebConfigConnStrings.ReadWithEncoding(configPath);
            var section = SectionRx.Match(text);
            if (!section.Success)
                throw new InvalidOperationException("Could not locate <appSettings> in the file text.");

            var body = section.Groups[2].Value;
            foreach (var kv in values)
                body = PatchKey(body, kv.Key, kv.Value);

            var bodyGroup = section.Groups[2];
            patched = text.Substring(0, bodyGroup.Index) + body + text.Substring(bodyGroup.Index + bodyGroup.Length);
        }
        catch (Exception ex)
        {
            result.Error = ex.Message;
            return result;
        }

        if (patched == text) return result;

        try
        {
            if (makeBackup) result.BackupPath = WebConfigConnStrings.CreateBackup(configPath);
            WebConfigConnStrings.WriteWithEncoding(configPath, patched, encoding, bom);
            result.Changed = true;
        }
        catch (Exception ex)
        {
            result.Error = "Cannot write config: " + ex.Message;
            return result;
        }

        try
        {
            var after = Read(configPath, values.Keys);
            var wrong = values.Where(kv => !string.Equals(after[kv.Key], kv.Value, StringComparison.Ordinal))
                              .Select(kv => $"{kv.Key}={after[kv.Key]}").ToList();
            if (wrong.Count > 0)
                result.Error = "Verification failed — file now reads " + string.Join(", ", wrong);
        }
        catch (Exception ex)
        {
            result.Error = "Config was written but can no longer be parsed — restore the backup. " + ex.Message;
        }
        return result;
    }

    private static string PatchKey(string body, string key, string value)
    {
        var keyRx = new Regex(@"\bkey\s*=\s*([""'])" + Regex.Escape(key) + @"\1", RegexOptions.IgnoreCase);
        var matched = false;

        var output = AddOrCommentRx.Replace(body, m =>
        {
            if (m.Value.StartsWith("<!--", StringComparison.Ordinal) || !keyRx.IsMatch(m.Value)) return m.Value;
            return ValueRx.Replace(m.Value, v =>
            {
                matched = true;
                var quote = v.Groups[2].Value;
                return v.Groups[1].Value + quote + EscapeAttribute(value) + quote;
            }, 1);
        });

        if (!matched)
            throw new InvalidOperationException($"Could not locate <add key=\"{key}\" value=\"...\"/> in the file text.");
        return output;
    }

    private static string EscapeAttribute(string value) =>
        value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;")
             .Replace("\"", "&quot;").Replace("'", "&apos;");
}
