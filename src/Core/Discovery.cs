using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace AutocadPatch.Core;

/// <summary>
/// Scans a machine for existing AutoCAD installs. Used by the "info" command in
/// verbose mode and by tools that need to know which payload is on disk before
/// running anything. Read-only, no registry writes.
/// </summary>
public static partial class Discovery
{
    private static readonly string[] Roots =
    {
        @"C:\Program Files\Autodesk",
        @"C:\Program Files (x86)\Autodesk",
    };

    public static IEnumerable<Installation> FindInstallations()
    {
        foreach (var root in Roots.Where(Directory.Exists))
        {
            foreach (var dir in SafeEnumerate(root))
            {
                var exe = Path.Combine(dir, "acad.exe");
                if (!File.Exists(exe)) continue;

                var meta = PeHelper.ReadVersionInfo(exe);
                if (meta is null) continue;

                yield return new Installation(dir, meta.ProductVersion, meta.IsPatched);
            }
        }
    }

    public static bool HasAny(out int count)
    {
        count = FindInstallations().Count();
        return count > 0;
    }

    public static string? GuessSupportPath(string installDir)
    {
        // %APPDATA%\Autodesk\AutoCAD <year>\<lang>\support — pick the newest profile
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var autodesk = Path.Combine(appData, "Autodesk");
        if (!Directory.Exists(autodesk)) return null;

        return SafeEnumerate(autodesk)
            .Where(d => YearPattern().IsMatch(Path.GetFileName(d)))
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .Select(d => Path.Combine(d, "support"))
            .FirstOrDefault(Directory.Exists);
    }

    private static IEnumerable<string> SafeEnumerate(string root)
    {
        IEnumerable<string> dirs;
        try { dirs = Directory.EnumerateDirectories(root); }
        catch (UnauthorizedAccessException) { yield break; }
        catch (IOException) { yield break; }

        foreach (var d in dirs) yield return d;
    }

    [GeneratedRegex(@"AutoCAD\s+20\d\d")]
    private static partial Regex YearPattern();
}

public sealed record Installation(string Directory, string Version, bool IsPatched);
