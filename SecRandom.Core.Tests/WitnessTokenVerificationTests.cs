using System.Text;
using Org.BouncyCastle.Asn1;
using Org.BouncyCastle.Asn1.Sec;
using Org.BouncyCastle.Crypto.Generators;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Crypto.Signers;
using Org.BouncyCastle.Math;
using Org.BouncyCastle.Security;
using Org.BouncyCastle.X509;
using SecRandom.Services.Verification;

namespace SecRandom.Core.Tests;

/// <summary>
///     Receipt signature verification must not depend on the Windows CNG provider: some hosts ship a broken
///     provider that fails before any key material is touched, and a healthy receipt must still verify there.
///     The token here is produced with BouncyCastle, so this also exercises the managed fallback on such a host.
/// </summary>
public sealed class WitnessTokenVerificationTests
{
    [Fact]
    public void VerifiesATokenSignedWithAPublishedKey()
    {
        var random = new SecureRandom();
        var generator = new ECKeyPairGenerator();
        generator.Init(new ECKeyGenerationParameters(SecObjectIdentifiers.SecP256r1, random));
        var pair = generator.GenerateKeyPair();

        var publicKey = SubjectPublicKeyInfoFactory.CreateSubjectPublicKeyInfo(pair.Public).GetDerEncoded();
        var proofId = Guid.NewGuid();
        var payload = Encoding.UTF8.GetBytes(
            $$"""{"proofId":"{{proofId:D}}","keyId":"test-key","mode":"offline-reproducible"}""");

        var signer = new ECDsaSigner();
        signer.Init(true, pair.Private);
        // The witness signs ECDSA-P256-SHA256; ECDsaSigner consumes the digest.
        var signature = signer.GenerateSignature(System.Security.Cryptography.SHA256.HashData(payload));
        var derSignature = new DerSequence(
                new DerInteger(signature[0]),
                new DerInteger(signature[1]))
            .GetDerEncoded();

        var token = WitnessClient.ToBase64Url(payload) + "." + WitnessClient.ToBase64Url(derSignature);

        var receipt = WitnessClient.VerifyToken<WitnessReceipt>(
            token,
            [("test-key", Convert.ToBase64String(publicKey))]);

        Assert.Equal(proofId, receipt.ProofId);
        Assert.Equal("test-key", receipt.KeyId);
    }
}
