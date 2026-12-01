using AutocadPatch.Core;
using Xunit;

namespace AutocadPatch.Tests;

public class ProductKeyTests
{
    [Theory]
    [InlineData("DESKTOP-8FK2L")]
    [InlineData("workstation-a")]
    [InlineData("  spaced seed  ")]
    public void Derive_produces_valid_key(string seed)
    {
        var key = ProductKey.Derive(seed);
        Assert.True(ProductKey.Validate(key.Formatted));
    }

    [Fact]
    public void Derive_is_deterministic_modulo_normalisation()
    {
        var a = ProductKey.Derive("machine-01");
        var b = ProductKey.Derive("  MACHINE-01  ");
        Assert.Equal(a.Formatted, b.Formatted);
    }

    [Fact]
    public void Different_seeds_diverge()
    {
        var a = ProductKey.Derive("machine-01");
        var b = ProductKey.Derive("machine-02");
        Assert.NotEqual(a.Formatted, b.Formatted);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Empty_seed_throws(string seed)
    {
        Assert.Throws<ArgumentException>(() => ProductKey.Derive(seed));
    }

    [Theory]
    [InlineData("ABCDE-FGHJK-MNPQR-STVWX-YZ012")]
    [InlineData("abcde-fghjk-mnpqr-stvwx-yz012")]
    public void Validate_accepts_well_formed(string key)
    {
        Assert.True(ProductKey.Validate(key));
    }

    [Theory]
    [InlineData("ABCDE-FGHJK")]
    [InlineData("ABCDE-FGHJK-MNPQR-STVWX-YZ01I")] // I is not in the alphabet
    [InlineData("")]
    public void Validate_rejects_malformed(string key)
    {
        Assert.False(ProductKey.Validate(key));
    }
}

public class SignatureScannerTests
{
    [Fact]
    public void Finds_exact_sequence()
    {
        var hay = new byte[] { 0x00, 0xE8, 0x11, 0x22, 0x84, 0xC0, 0x00 };
        var hit = SignatureScanner.Find(hay, "E8 11 22 84 C0", textBase: 0);
        Assert.Equal(1, hit);
    }

    [Fact]
    public void Wildcards_match_anything()
    {
        var hay = new byte[] { 0x90, 0xE8, 0xAA, 0xBB, 0x84, 0xC0 };
        var hit = SignatureScanner.Find(hay, "E8 ?? ?? 84 C0", textBase: 0);
        Assert.Equal(1, hit);
    }

    [Fact]
    public void Returns_null_on_miss()
    {
        var hay = new byte[] { 0x90, 0x90, 0x90 };
        Assert.Null(SignatureScanner.Find(hay, "E8 11 22", textBase: 0));
    }

    [Fact]
    public void Honours_text_base_lower_bound()
    {
        var hay = new byte[] { 0xE8, 0x11, 0x22, 0x00, 0xE8, 0x11, 0x22 };
        Assert.Equal(4, SignatureScanner.Find(hay, "E8 11 22", textBase: 3));
    }
}
