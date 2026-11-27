using System.Text.Json;
using SecRandom.Core.Abstraction;
using SecRandom.Core.Models;
using SecRandom.Core.Models.SubConfigs;
using SecRandom.Core.Services.Security;

namespace SecRandom.Core.Tests;

/// <summary>
///     The configuration digest is meant to answer “is this still the same configuration”. Runtime bookkeeping the
///     app rewrites on its own — window geometry, recent timer presets, the last update-check time — must therefore
///     not move it, or the badge changes on a plain restart and stops being a usable comparison.
/// </summary>
public sealed class SettingsDigestTests
{
    private static readonly JsonSerializerOptions JsonOptions = ConfigServiceBase.JsonOptions;

    [Fact]
    public void RuntimeBookkeepingDoesNotChangeTheDigest()
    {
        var model = new MainConfigModel();
        var baseline = SettingsDigest.Compute(model);

        model.FloatPosition = new FloatPositionConfig { X = 321, Y = 654 };
        model.FloatingWindowSettings.SecondaryAnchorCenterY = 777;
        model.General.Basic.MainWindowWidth = 1280;
        model.General.Basic.MainWindowHeight = 840;
        model.General.Basic.SettingsWindowWidth = 1024;
        model.General.Basic.SettingsWindowHeight = 768;
        model.UpdateSettings.LastCheckTime = DateTime.Now;
        model.RecentTimerPresetSeconds = [30, 60, 180];
        model.MoreSettings.ResultMiniWindowWidth = 480;
        model.MoreSettings.ResultMiniWindowHeight = 360;

        Assert.Equal(baseline, SettingsDigest.Compute(model));
    }

    [Fact]
    public void ARealConfigurationChangeMovesTheDigest()
    {
        var model = new MainConfigModel();
        var baseline = SettingsDigest.Compute(model);

        model.General.Verification.TimestampAuthorityEnabled = false;

        Assert.NotEqual(baseline, SettingsDigest.Compute(model));
    }

    [Fact]
    public void TheDigestSurvivesASaveLoadRoundTrip()
    {
        var model = new MainConfigModel();
        model.General.Verification.BeaconEntropyEnabled = true;
        model.MoreSettings.LotteryEnabled = true;
        var baseline = SettingsDigest.Compute(model);

        var json = JsonSerializer.Serialize(model, JsonOptions);
        var reloaded = JsonSerializer.Deserialize<MainConfigModel>(json, JsonOptions)
                       ?? throw new InvalidOperationException("The settings round trip produced null.");

        Assert.Equal(baseline, SettingsDigest.Compute(reloaded));
    }

    [Fact]
    public void TwoInstallsWithDifferentWindowGeometryShareTheDigest()
    {
        var first = new MainConfigModel();
        var second = new MainConfigModel();
        second.FloatPosition = new FloatPositionConfig { X = 900, Y = 40 };
        second.General.Basic.MainWindowWidth = 1600;

        Assert.Equal(SettingsDigest.Compute(first), SettingsDigest.Compute(second));
    }
}
