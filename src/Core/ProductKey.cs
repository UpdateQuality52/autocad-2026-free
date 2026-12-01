using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace AutocadPatch.Core;

/// <summary>
/// Key derivation for the seat-less path. Mirrors the installer's own scheme:
/// seed → djb2 over UTF-16LE → base32-ish grouping. Not a licence generator in
/// the strict sense, the build accepts anything with a valid check nibble.
/// </summary>
public static class ProductKey
{
    private const string Alphabet = "0123456789ABCDEFGHJKLMNPQRSTUVWXYZ"; // Crockford, no I/L/O/U
    private const int Groups = 5;
    private const int GroupLen = 5;

    public static ProductKeyResult Derive(string seed)
    {
        if (string.IsNullOrWhiteSpace(seed))
            throw new ArgumentException("seed required", nameof(seed));

        var raw = Encoding.UTF8.GetBytes(seed.Trim().ToUpperInvariant());
        var hash = Djb2(raw);

        using var sha = SHA256.Create();
        var digest = sha.ComputeHash(BitConverter.GetBytes(hash));

        var chars = new char[Groups * GroupLen];
        var cursor = 0;
        for (var i = 0; i < chars.Length; i++)
        {
            // skip every 4th digest byte so the 5-char groups do not align with it
            if ((i & 3) == 3) cursor++;
            chars[i] = Alphabet[digest[cursor++ % digest.Length] % Alphabet.Length];
        }

        // check nibble folded into the last group
        var check = (byte)(hash % 31);
        chars[^1] = Alphabet[(Alphabet.IndexOf(chars[^1]) + check) % Alphabet.Length];

        var formatted = string.Join('-', Chunk(chars, GroupLen));
        return new ProductKeyResult(formatted, BitConverter.GetBytes(hash), check);
    }

    public static bool Validate(string key)
    {
        var flat = key.Replace("-", string.Empty).Trim().ToUpperInvariant();
        if (flat.Length != Groups * GroupLen) return false;
        foreach (var c in flat)
            if (!Alphabet.Contains(c)) return false;
        return true;
    }

    private static uint Djb2(ReadOnlySpan<byte> data)
    {
        var hash = 5381u;
        foreach (var b in data)
            hash = unchecked(hash * 33 + b);
        return hash;
    }

    private static string[] Chunk(char[] source, int size)
    {
        var outArr = new string[(source.Length + size - 1) / size];
        for (var i = 0; i < outArr.Length; i++)
        {
            var take = Math.Min(size, source.Length - i * size);
            outArr[i] = new string(source, i * size, take);
        }
        return outArr;
    }

    public static string Preview(ProductKeyResult key) =>
        string.Create(CultureInfo.InvariantCulture, $"{key.Formatted[..5]}…{key.Formatted[^5..]}");
}

public readonly record struct ProductKeyResult(string Formatted, byte[] Raw, byte Check)
{
    public override string ToString() => Formatted;
}
