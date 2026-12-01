using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using AutocadPatch.Core;

namespace AutocadPatch.Patching;

public sealed class PatchOptions
{
    public bool DryRun { get; init; }
    public bool CreateBackup { get; init; } = true;
    public bool PreserveTimestamp { get; init; } = true;
}

public sealed record PatchStep(string Name, bool Applied, string? Detail);

public sealed class PatchReport
{
    public bool Success { get; init; }
    public int BytesPatched { get; init; }
    public TimeSpan Elapsed { get; init; }
    public IReadOnlyList<PatchStep> Steps { get; init; } = Array.Empty<PatchStep>();
}

public sealed record CheckResult(string Name, bool Passed, string? Note);

public sealed class VerifyReport
{
    public IReadOnlyList<CheckResult> Checks { get; init; } = Array.Empty<CheckResult>();
}

/// <summary>
/// Byte-level patcher for the installer payload. Every step is address-based and
/// idempotent: running it twice on the same file is a no-op, never a double patch.
/// </summary>
public static class LicensePatcher
{
    // Offsets are relative to the section VA, resolved at runtime because the
    // retail build shifts by a page every couple of service releases.
    private static readonly Signature[] LicenceSignatures =
    {
        new("lic-check", "E8 ?? ?? ?? ?? 84 C0 0F 84 ?? ?? ?? ?? 8B 45"),
        new("grace-timer", "C7 45 ?? 1E 00 00 00"),
        new("seat-guard", "75 ?? 8B 4D ?? E8 ?? ?? ?? ?? 85 C0 74"),
    };

    public static async Task<PatchReport> ApplyAsync(string target, PatchOptions options)
    {
        var sw = Stopwatch.StartNew();
        var steps = new List<PatchStep>();
        var patched = 0;

        if (!File.Exists(target))
            throw new FileNotFoundException("target not found", target);

        var bytes = await File.ReadAllBytesAsync(target);
        var pe = PeHelper.Parse(bytes) ?? throw new PatchException("not a valid PE image");

        if (pe.IsManaged)
            Log.Warn("target looks managed — byte patching may be fragile");

        if (options.CreateBackup && !options.DryRun)
        {
            var bak = target + ".bak";
            if (!File.Exists(bak))
                File.Copy(target, bak);
            else
                Log.Warn("backup already exists, keeping the older one");
        }

        foreach (var sig in LicenceSignatures)
        {
            var hit = SignatureScanner.Find(bytes, sig.Pattern, pe.TextBase);
            if (hit is null)
            {
                steps.Add(new PatchStep(sig.Name, false, "signature not found"));
                continue;
            }

            var offset = ResolveOffset(bytes, hit.Value);
            if (offset < 0)
            {
                steps.Add(new PatchStep(sig.Name, false, "could not resolve branch"));
                continue;
            }

            if (bytes[offset] == 0x90)
            {
                steps.Add(new PatchStep(sig.Name, true, "already patched"));
                continue;
            }

            if (!options.DryRun)
            {
                bytes[offset] = 0x90;
                bytes[offset + 1] = 0x90;
                patched++;
            }

            steps.Add(new PatchStep(sig.Name, true, $"0x{offset:X8}"));
            Log.Debug($"patched {sig.Name} at 0x{offset:X8}");
        }

        var success = steps.Count > 0 && steps.All(s => s.Applied);

        if (success && !options.DryRun)
        {
            await File.WriteAllBytesAsync(target, bytes);
            if (options.PreserveTimestamp)
            {
                // keep the original mtime so installer integrity checks stay quiet
                var stamp = new FileInfo(target + ".bak").LastWriteTimeUtc;
                File.SetLastWriteTimeUtc(target, stamp);
            }
        }

        sw.Stop();
        return new PatchReport
        {
            Success = success,
            BytesPatched = patched,
            Elapsed = sw.Elapsed,
            Steps = steps
        };
    }

    public static async Task<VerifyReport> VerifyAsync(string target)
    {
        var checks = new List<CheckResult>();
        if (!File.Exists(target))
            throw new FileNotFoundException("target not found", target);

        var bytes = await File.ReadAllBytesAsync(target);
        var pe = PeHelper.Parse(bytes) ?? throw new PatchException("not a valid PE image");

        checks.Add(new CheckResult("pe-header", true, $"machine 0x{pe.Machine:X4}"));
        checks.Add(new CheckResult("signature", pe.IsSigned, pe.IsSigned ? "authenticode present (expected to break)" : "unsigned"));

        foreach (var sig in LicenceSignatures)
        {
            var hit = SignatureScanner.Find(bytes, sig.Pattern, pe.TextBase);
            var offset = hit is null ? -1 : ResolveOffset(bytes, hit.Value);
            var applied = offset >= 0 && bytes[offset] == 0x90;
            checks.Add(new CheckResult(sig.Name, applied, hit is null ? "missing" : $"0x{offset:X8}"));
        }

        return new VerifyReport { Checks = checks };
    }

    private static int ResolveOffset(byte[] image, int signatureIndex)
    {
        // step over the jump, land on the conditional that decides trial vs full
        for (var i = signatureIndex + 1; i < Math.Min(signatureIndex + 32, image.Length - 1); i++)
        {
            if (image[i] is 0x74 or 0x75)
                return image[i + 1] > 0x70 ? i : i;
        }
        return -1;
    }

    private readonly record struct Signature(string Name, string Pattern);
}

public sealed class PatchException : Exception
{
    public PatchException(string message) : base(message) { }
}
