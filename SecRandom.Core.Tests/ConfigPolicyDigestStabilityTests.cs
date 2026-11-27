using System.Text.Json;
using SecRandom.Core.Abstraction;
using SecRandom.Core.Models;
using SecRandom.Core.Models.SubConfigs;
using SecRandom.Core.Services.Security;

namespace SecRandom.Core.Tests;

/// <summary>
///     The detached-signature digest is computed from the live model, so it must survive a save/load round trip:
///     the settings an operator signs are the settings the next start loads.
/// </summary>
public sealed class ConfigPolicyDigestStabilityTests
{
    private static readonly JsonSerializerOptions JsonOptions = ConfigServiceBase.JsonOptions;

    [Fact]
    public void DigestSurvivesASaveLoadRoundTrip()
    {
        var model = new MainConfigModel();
        var security = new SecuritySettingsConfig();
        var before = ConfigPolicyDigest.Compute(model, security);

        var modelJson = JsonSerializer.Serialize(model, JsonOptions);
        var reloaded = JsonSerializer.Deserialize<MainConfigModel>(modelJson, JsonOptions)
                       ?? throw new InvalidOperationException("The settings round trip produced null.");
        var securityJson = JsonSerializer.Serialize(security, JsonOptions);
        var reloadedSecurity = JsonSerializer.Deserialize<SecuritySettingsConfig>(securityJson, JsonOptions)
                               ?? throw new InvalidOperationException("The security round trip produced null.");

        var after = ConfigPolicyDigest.Compute(reloaded, reloadedSecurity);

        Assert.Equal(Convert.ToBase64String(before), Convert.ToBase64String(after));
    }
}
