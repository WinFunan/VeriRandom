using System.IO;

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

    private static string GetRepositoryPath(string relativePath) =>
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", relativePath));
}
