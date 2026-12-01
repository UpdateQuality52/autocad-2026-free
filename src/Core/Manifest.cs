using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace AutocadPatch.Core;

/// <summary>
/// Loads config/channel.json — a manifest of the offsets we know about per build.
/// Unknown builds fall back to signature scanning, this just short-circuits it.
/// </summary>
public static class Manifest
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    public static ManifestData? Load(string? path = null)
    {
        path ??= Path.Combine(AppContext.BaseDirectory, "config", "channel.json");
        if (!File.Exists(path)) return null;

        try
        {
            return JsonSerializer.Deserialize<ManifestData>(File.ReadAllText(path), JsonOpts);
        }
        catch (JsonException)
        {
            Log.Warn($"manifest at {path} is not valid json, ignoring");
            return null;
        }
    }

    public static ChannelEntry? Resolve(ManifestData? manifest, string version)
    {
        if (manifest is null) return null;
        return manifest.Channels
            .FirstOrDefault(c => string.Equals(c.Version, version, StringComparison.OrdinalIgnoreCase));
    }
}

public sealed class ManifestData
{
    public int Schema { get; set; } = 1;
    public List<ChannelEntry> Channels { get; set; } = new();
}

public sealed class ChannelEntry
{
    public required string Version { get; set; }
    public required string Sha256 { get; set; }
    public long Size { get; set; }
    public Dictionary<string, long> Offsets { get; set; } = new();
    public bool Deprecated { get; set; }
}
