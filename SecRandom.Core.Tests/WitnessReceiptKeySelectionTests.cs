using SecRandom.Services.Verification;

namespace SecRandom.Core.Tests;

/// <summary>
///     The receipt key-ring rule: a token that names a published key may only verify with that key, while a
///     token from before the key ids existed falls back to every trusted key.
/// </summary>
public sealed class WitnessReceiptKeySelectionTests
{
    private static readonly (string? KeyId, string PublicKey)[] Keys =
    [
        ("p256-witness", "witness"),
        (null, "sectl-notary")
    ];

    [Fact]
    public void AReceiptNamingAPublishedKeyOnlyUsesThatKey()
    {
        var selected = WitnessClient.SelectReceiptKeys("p256-witness", Keys);

        var key = Assert.Single(selected);
        Assert.Equal("p256-witness", key.KeyId);
    }

    [Fact]
    public void AReceiptWithoutAKeyIdFallsBackToEveryTrustedKey()
    {
        var selected = WitnessClient.SelectReceiptKeys(null, Keys);

        Assert.Equal(Keys, selected);
    }

    [Fact]
    public void AnUnknownKeyIdFallsBackToEveryTrustedKeySoOlderReceiptsStillVerify()
    {
        var selected = WitnessClient.SelectReceiptKeys("p256-unknown", Keys);

        Assert.Equal(Keys, selected);
    }

    [Fact]
    public void TheShippedKeyRingCarriesTheWitnessKeyFirstAndTheLegacyNotaryKeyAsFallback()
    {
        var witness = WitnessClient.TrustedReceiptKeys[0];
        Assert.Equal("p256-ef512914deb4ae56", witness.KeyId);
        Assert.Null(WitnessClient.TrustedReceiptKeys[1].KeyId);
        Assert.Equal("https://witness.yeyixiao.com/", WitnessClient.WitnessServiceUrl);
    }
}
