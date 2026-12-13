using System.IO;
using System.Reflection;
using SecRandom.Services.Ipc;

namespace SecRandom.Core.Tests;

/// <summary>
///     The URI/IPC router is resolved lazily, so a missing constructor dependency does not fail a build or a
///     normal startup — it crashes the first time a link or an automation client sends a command. These guards
///     pin the registrations the router and the desktop v2 automation pipe need.
/// </summary>
public sealed class IpcRouteRegistrationTests
{
    [Fact]
    public void ProtocolCommandRouterHasItsPageRouteResolverRegistration()
    {
        var source = File.ReadAllText(GetRepositoryPath("SecRandom/App.axaml.cs"));

        Assert.Contains("services.AddSingleton<ProtocolCommandRouter>();", source, StringComparison.Ordinal);
        Assert.Contains("services.AddSingleton<PageRouteResolver>();", source, StringComparison.Ordinal);
    }

    [Fact]
    public void DesktopAutomationPipelineRegistersItsHostedServices()
    {
        var source = File.ReadAllText(GetRepositoryPath("SecRandom/App.axaml.cs"));

        Assert.Contains("services.AddSingleton<AutomationCommandRegistry>();", source, StringComparison.Ordinal);
        Assert.Contains("services.AddSingleton<AutomationEventServer>();", source, StringComparison.Ordinal);
        Assert.Contains("services.AddSingleton<AutomationIpcServer>();", source, StringComparison.Ordinal);
        Assert.Contains(
            "services.AddHostedService(provider => provider.GetRequiredService<AutomationIpcServer>());",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void CourseRosterPageAndServicesAreRegistered()
    {
        var source = File.ReadAllText(GetRepositoryPath("SecRandom/App.axaml.cs"));

        Assert.Contains("services.AddSettingsPage<CourseRosterSettingsPage>(", source, StringComparison.Ordinal);
        Assert.Contains("services.AddSingleton<CourseRosterCourseCatalog>();", source, StringComparison.Ordinal);
        Assert.Contains("services.AddSingleton<CourseRosterMappingService>();", source, StringComparison.Ordinal);
        Assert.Contains("services.AddSingleton<CourseHistoryIsolationService>();", source, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("roll_call/quick_draw", false)]
    [InlineData("quick_draw", false)]
    [InlineData("roll_call/start", true)]
    [InlineData("lottery/start", true)]
    [InlineData("tray/restart", true)]
    public void UrlActivationBlocksEveryDrawExceptQuickDraw(string route, bool expectedBlocked)
    {
        var method = typeof(ProtocolCommandRouter).GetMethod(
            "IsActivationForbidden",
            BindingFlags.NonPublic | BindingFlags.Static);
        var blocked = Assert.IsType<bool>(method?.Invoke(null, [route]));

        Assert.Equal(expectedBlocked, blocked);
    }

    private static string GetRepositoryPath(string relativePath) =>
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", relativePath));
}
