using FinanceManager.Infrastructure.Statements.Files;
using System.Text;

namespace FinanceManager.Tests.Statements;

/// <summary>
/// Covers <see cref="SparkasseMt940Format.TryDeriveGermanIban"/> directly: the mod-97 check digit
/// computation for the <c>BLZ/Kontonummer</c> shape (incl. the zero-padding of shorter account numbers
/// and the <c>IBAN mod 97 == 1</c> self-check), the adoption of already-IBAN values and the rejection of
/// non-derivable account identifications.
/// </summary>
public sealed class SparkasseMt940FormatTests_Iban
{
    /// <summary>
    /// The mod-97 procedure must reproduce the evidenced IBAN
    /// (<c>40050150/0454091869</c> → <c>DE60400501500454091869</c>) and further independently computed
    /// pairs.
    /// </summary>
    /// <param name="accountIdentification">The <c>:25:</c> content in <c>BLZ/Kontonummer</c> shape.</param>
    /// <param name="expectedIban">The expected German IBAN.</param>
    [Theory]
    [InlineData("40050150/0454091869", "DE60400501500454091869")]
    [InlineData("10000000/0000000001", "DE50100000000000000001")]
    [InlineData("70020270/0001234567", "DE86700202700001234567")]
    [InlineData("50010517/0123456789", "DE41500105170123456789")]
    public void TryDeriveGermanIban_ShouldComputeCheckDigits(string accountIdentification, string expectedIban)
    {
        var derived = SparkasseMt940Format.TryDeriveGermanIban(accountIdentification, out var iban);

        Assert.True(derived);
        Assert.Equal(expectedIban, iban);
    }

    /// <summary>
    /// Account numbers shorter than ten digits are left-padded with zeros inside the BBAN; the result is
    /// additionally self-verified by the <c>IBAN mod 97 == 1</c> invariant.
    /// </summary>
    /// <param name="accountIdentification">The <c>:25:</c> content in <c>BLZ/Kontonummer</c> shape.</param>
    /// <param name="expectedIban">The expected German IBAN.</param>
    [Theory]
    [InlineData("40050150/1", "DE14400501500000000001")]
    [InlineData("70020270/1234567", "DE86700202700001234567")]
    public void TryDeriveGermanIban_ShouldPadAccountTo10Digits(string accountIdentification, string expectedIban)
    {
        var derived = SparkasseMt940Format.TryDeriveGermanIban(accountIdentification, out var iban);

        Assert.True(derived);
        Assert.Equal(expectedIban, iban);
        Assert.Equal(1, ComputeIbanMod97(iban!));
    }

    /// <summary>
    /// A <c>:25:</c> value that already is an IBAN is adopted directly, whitespace inside the raw value
    /// tolerated and removed.
    /// </summary>
    [Fact]
    public void TryDeriveGermanIban_ShouldAdoptExistingIban()
    {
        var derived = SparkasseMt940Format.TryDeriveGermanIban("DE60 4005 0150 0454 0918 69", out var iban);

        Assert.True(derived);
        Assert.Equal("DE60400501500454091869", iban);
    }

    /// <summary>
    /// Values matching neither the <c>BLZ/Kontonummer</c> nor the IBAN shape - account numbers longer
    /// than ten digits, non-numeric parts, deviating bank code lengths, non-ASCII digits (e.g.
    /// Arabic-Indic digits) or arbitrary text - are not derivable and leave the header IBAN empty.
    /// </summary>
    /// <param name="accountIdentification">The <c>:25:</c> content to reject.</param>
    [Theory]
    [InlineData("40050150/12345678901")]
    [InlineData("4005015/12345")]
    [InlineData("40050150/123ABC")]
    [InlineData("ABCDEF/123456789")]
    [InlineData("40050150/١٢٣4567890")]
    [InlineData("٤0050150/123456789")]
    [InlineData("")]
    [InlineData("kein-konto")]
    [InlineData(" ")]
    public void TryDeriveGermanIban_ShouldReturnFalse_ForNonDerivable(string accountIdentification)
    {
        var derived = SparkasseMt940Format.TryDeriveGermanIban(accountIdentification, out var iban);

        Assert.False(derived);
        Assert.Null(iban);
    }

    /// <summary>
    /// Computes the ISO 13616 remainder (<c>IBAN mod 97</c>) of an IBAN - must be 1 for a valid IBAN.
    /// </summary>
    /// <param name="iban">The IBAN to verify.</param>
    /// <returns>The mod-97 remainder.</returns>
    private static int ComputeIbanMod97(string iban)
    {
        var rearranged = iban.Substring(4) + iban.Substring(0, 4);
        var digits = new StringBuilder(rearranged.Length * 2);
        foreach (var character in rearranged)
        {
            digits.Append(char.IsLetter(character) ? (character - 'A' + 10).ToString() : character.ToString());
        }

        var remainder = 0;
        foreach (var character in digits.ToString())
        {
            remainder = (remainder * 10 + (character - '0')) % 97;
        }

        return remainder;
    }
}
