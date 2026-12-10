using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using TiktokStreakSaver.Models;

namespace TiktokStreakSaver.Services;

public sealed class TikTokPickerConfig
{
    public string Mode { get; set; } = string.Empty;
    public string OwnHandle { get; set; } = string.Empty;
    public int MaxResults { get; set; } = TikTokPickerService.MaxResults;
    public int MaxChats { get; set; } = TikTokPickerService.MaxChats;
}

public sealed class TikTokPickerAccount
{
    public string? Handle { get; set; }
    public string? Name { get; set; }
    public string? Avatar { get; set; }
}

public sealed class TikTokPickerEntry
{
    public string? Kind { get; set; }
    public string? Handle { get; set; }
    public string? Name { get; set; }
    public string? Avatar { get; set; }
}

public sealed class TikTokPickerState
{
    public bool Done { get; set; }
    public string? Error { get; set; }
    public TikTokPickerAccount? Account { get; set; }
    public List<TikTokPickerEntry>? Items { get; set; }
    public int Skipped { get; set; }
    public int Scanned { get; set; }
    public bool Capped { get; set; }
}

[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(TikTokPickerConfig))]
[JsonSerializable(typeof(TikTokPickerState))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
internal partial class TikTokPickerJsonContext : JsonSerializerContext;

/// <summary>A validated, display-safe candidate. All source text is untrusted page content.</summary>
public sealed record TikTokCandidate(bool IsGroup, string Handle, string Name, string? AvatarUrl)
{
    /// <summary>The value the sending automation matches: the @handle, or the group name.</summary>
    public string MatchKey => IsGroup ? Name : Handle;
}

/// <summary>Script building, result validation and saving for "Pick friends from TikTok".</summary>
public static class TikTokPickerService
{
    public const int MaxResults = 200;
    public const int MaxChats = 100;
    private const int MaxNameLength = 80;

    private const string ConfigPlaceholder = "/*__CONFIG__*/null";

    public const string PollScript =
        "(function(){return window.__ssPicker?JSON.stringify(window.__ssPicker):'';})()";

    public const string StopScript =
        "(function(){if(window.__ssPicker){window.__ssPicker.stop=true;}})()";

    public static async Task<string> BuildScriptAsync(string mode, string ownHandle = "")
    {
        await using var stream = await FileSystem.OpenAppPackageFileAsync("tiktok_picker.js");
        using var reader = new StreamReader(stream);
        var script = await reader.ReadToEndAsync();
        var config = JsonSerializer.Serialize(
            new TikTokPickerConfig { Mode = mode, OwnHandle = ownHandle },
            TikTokPickerJsonContext.Default.TikTokPickerConfig);
        return script.Replace(ConfigPlaceholder, config, StringComparison.Ordinal);
    }

    /// <summary>Parses Android's EvaluateJavascript result (a JSON-encoded JSON string).</summary>
    public static TikTokPickerState? ParseState(string? raw)
    {
        if (string.IsNullOrEmpty(raw) || raw == "null" || raw.Length > 2_000_000)
            return null;

        try
        {
            var json = JsonSerializer.Deserialize(raw, TikTokPickerJsonContext.Default.String);
            return string.IsNullOrEmpty(json)
                ? null
                : JsonSerializer.Deserialize(json, TikTokPickerJsonContext.Default.TikTokPickerState);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static bool IsValidHandle(string? handle) =>
        !string.IsNullOrEmpty(handle) && handle.Length <= 32 &&
        handle.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_');

    /// <summary>Removes control, bidi-override and line-break characters and limits the length.</summary>
    public static string CleanText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        var builder = new StringBuilder();
        foreach (var rune in value.EnumerateRunes())
        {
            var category = Rune.GetUnicodeCategory(rune);
            // Zero-width (non-)joiners and emoji tag characters are legitimate format characters.
            if (category is UnicodeCategory.Control or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator ||
                (category == UnicodeCategory.Format && rune.Value is not (0x200C or 0x200D) && rune.Value < 0xE0000))
                continue;

            if (builder.Length + rune.Utf16SequenceLength > MaxNameLength)
                break;
            builder.Append(rune.ToString());
        }

        return builder.ToString().Trim();
    }

    /// <summary>Only TikTok's own HTTPS image hosts are fetched.</summary>
    public static string? SafeAvatarUrl(string? url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            return null;

        string[] hosts = ["tiktok.com", "tiktokcdn.com", "tiktokcdn-us.com", "tiktokcdn-eu.com"];
        return hosts.Any(h => uri.Host == h || uri.Host.EndsWith("." + h, StringComparison.OrdinalIgnoreCase))
            ? uri.AbsoluteUri
            : null;
    }

    public static TikTokCandidate? ToCandidate(TikTokPickerEntry entry)
    {
        var name = CleanText(entry.Name);
        if (entry.Kind == "group")
        {
            // The sender looks for this text inside the chat header, so it must remain an exact
            // substring of what TikTok shows. Skip names that cleaning would have altered.
            var raw = entry.Name?.Trim() ?? string.Empty;
            return name.Length > 0 && raw.StartsWith(name, StringComparison.Ordinal)
                ? new TikTokCandidate(true, string.Empty, name, SafeAvatarUrl(entry.Avatar))
                : null;
        }

        return entry.Kind == "dm" && IsValidHandle(entry.Handle)
            ? new TikTokCandidate(false, entry.Handle!, name, SafeAvatarUrl(entry.Avatar))
            : null;
    }

    public static bool IsAlreadyAdded(IEnumerable<FriendConfig> friends, TikTokCandidate candidate) =>
        friends.Any(f => f.IsGroup == candidate.IsGroup &&
            string.Equals(
                (candidate.IsGroup ? f.DisplayName : f.Username?.TrimStart('@'))?.Trim(),
                candidate.MatchKey,
                StringComparison.OrdinalIgnoreCase));

    /// <summary>Appends the candidates that are not in the list yet, in a single save.</summary>
    public static bool TryAdd(SettingsService settings, IEnumerable<TikTokCandidate> candidates,
        out int added, out string? error)
    {
        added = 0;
        error = null;
        lock (SettingsService.FriendWriteLock)
        {
            var friends = settings.GetFriendsList();
            foreach (var candidate in candidates)
            {
                if (IsAlreadyAdded(friends, candidate))
                    continue;

                friends.Add(new FriendConfig
                {
                    Username = candidate.Handle,
                    DisplayName = candidate.Name,
                    IsGroup = candidate.IsGroup,
                    IsEnabled = true
                });
                added++;
            }

            return added == 0 || settings.TrySaveFriendsList(friends, out error);
        }
    }
}
