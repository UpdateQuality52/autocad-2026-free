using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace AutocadPatch.Core;

public sealed class PeImage
{
    public ushort Machine { get; init; }
    public uint TextBase { get; init; }
    public uint TextSize { get; init; }
    public bool IsManaged { get; init; }
    public bool IsSigned { get; init; }
}

public static class PeHelper
{
    private const ushort DosMagic = 0x5A4D;
    private const uint NtMagic = 0x00004550;
    private const int ComDescriptorDir = 14;
    private const int CertTableDir = 4;

    public static PeImage? Parse(ReadOnlySpan<byte> image)
    {
        if (image.Length < 0x40) return null;
        if (BinaryPrimitives.ReadUInt16LittleEndian(image) != DosMagic) return null;

        var lfanew = BinaryPrimitives.ReadInt32LittleEndian(image[0x3C..]);
        if (lfanew <= 0 || lfanew + 0x18 + 2 > image.Length) return null;
        if (BinaryPrimitives.ReadUInt32LittleEndian(image[lfanew..]) != NtMagic) return null;

        var coff = lfanew + 4;
        var machine = BinaryPrimitives.ReadUInt16LittleEndian(image[coff..]);
        var optSize = BinaryPrimitives.ReadUInt16LittleEndian(image[(coff + 16)..]);
        var optOff = coff + 20;
        if (optOff + optSize > image.Length) return null;

        var magic = BinaryPrimitives.ReadUInt16LittleEndian(image[optOff..]);
        if (magic is not (0x10B or 0x20B)) return null;

        var dirOff = magic == 0x10B ? optOff + 96 : optOff + 112;
        var textBase = 0u;
        var textSize = 0u;
        var managed = false;
        var signed = false;

        // section table
        var sectOff = optOff + optSize;
        var count = BinaryPrimitives.ReadUInt16LittleEndian(image[(coff + 2)..]);
        for (var i = 0; i < count && sectOff + 40 <= image.Length; i++, sectOff += 40)
        {
            var name = Encoding.ASCII.GetString(image.Slice(sectOff, 8)).TrimEnd('\0');
            var vsize = BinaryPrimitives.ReadUInt32LittleEndian(image[(sectOff + 8)..]);
            var va = BinaryPrimitives.ReadUInt32LittleEndian(image[(sectOff + 12)..]);
            if (name is ".text" && textBase == 0)
            {
                textBase = va;
                textSize = vsize;
            }
        }

        if (dirOff + (ComDescriptorDir + 1) * 8 <= image.Length)
        {
            var comRva = BinaryPrimitives.ReadUInt32LittleEndian(image[(dirOff + ComDescriptorDir * 8)..]);
            managed = comRva != 0;
        }

        if (dirOff + (CertTableDir + 1) * 8 <= image.Length)
        {
            var certSize = BinaryPrimitives.ReadUInt32LittleEndian(image[(dirOff + CertTableDir * 8 + 4)..]);
            signed = certSize != 0;
        }

        return new PeImage
        {
            Machine = machine,
            TextBase = textBase,
            TextSize = textSize,
            IsManaged = managed,
            IsSigned = signed
        };
    }

    public static VersionMeta? ReadVersionInfo(string path)
    {
        try
        {
            var fvi = System.Diagnostics.FileVersionInfo.GetVersionInfo(path);
            return new VersionMeta
            {
                ProductName = fvi.ProductName ?? "unknown",
                ProductVersion = fvi.ProductVersion ?? "0.0.0",
                CompanyName = fvi.CompanyName ?? "unknown",
                IsPatched = (fvi.FileDescription ?? string.Empty).Contains("commercial", StringComparison.OrdinalIgnoreCase)
            };
        }
        catch (IOException)
        {
            return null;
        }
    }
}

public sealed class VersionMeta
{
    public required string ProductName { get; init; }
    public required string ProductVersion { get; init; }
    public required string CompanyName { get; init; }
    public bool IsPatched { get; init; }
}

public static class SignatureScanner
{
    /// <summary>Wildcard-aware pattern search ("E8 ?? ?? 84 C0"). First hit wins.</summary>
    public static int? Find(ReadOnlySpan<byte> haystack, string pattern, uint textBase)
    {
        var (bytes, mask) = Compile(pattern);
        if (bytes.Length == 0) return null;

        var start = (int)Math.Min(textBase, (uint)haystack.Length);
        for (var i = start; i <= haystack.Length - bytes.Length; i++)
        {
            var ok = true;
            for (var j = 0; j < bytes.Length; j++)
            {
                if (mask[j] && haystack[i + j] != bytes[j]) { ok = false; break; }
            }
            if (ok) return i;
        }
        return null;
    }

    private static (byte[] Bytes, bool[] Mask) Compile(string pattern)
    {
        var parts = pattern.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var bytes = new byte[parts.Length];
        var mask = new bool[parts.Length];

        for (var i = 0; i < parts.Length; i++)
        {
            if (parts[i] is "?" or "??") { mask[i] = false; continue; }
            bytes[i] = Convert.ToByte(parts[i], 16);
            mask[i] = true;
        }
        return (bytes, mask);
    }
}

public static class Hashing
{
    public static string FileSha256(string path)
    {
        using var sha = System.Security.Cryptography.SHA256.Create();
        using var fs = File.OpenRead(path);
        return Convert.ToHexString(sha.ComputeHash(fs)).ToLowerInvariant();
    }
}
