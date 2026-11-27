namespace SecRandom.Core.Tests;

/// <summary>
///     Guards the control-node command dispatcher's registrations. The dispatcher takes every handler as a
///     constructor dependency, and the desktop host resolves it during startup; a handler that is implemented but
///     never registered therefore does not fail a build — it takes the whole application down on the first launch
///     with “Unable to resolve service for type …”. This test pins each injected handler to a registration in
///     <c>App.BuildHost()</c>.
/// </summary>
public sealed class ControlDispatcherRegistrationTests
{
    [Fact]
    public void EveryControlCommandHandlerIsRegisteredInBuildHost()
    {
        var source = File.ReadAllText(GetRepositoryPath("SecRandom/App.axaml.cs"));
        var constructor = typeof(SecRandom.Services.ControlNode.ControlCommandDispatcher)
            .GetConstructors()
            .Single();

        var missing = constructor.GetParameters()
            .Select(parameter => parameter.ParameterType)
            .Where(type => !source.Contains($"AddSingleton<{type.Name}>", StringComparison.Ordinal)
                           && !source.Contains($"AddSingleton<{type.Name},", StringComparison.Ordinal)
                           && !source.Contains($"AddTransient<{type.Name}>", StringComparison.Ordinal))
            .Select(type => type.Name)
            .ToArray();

        Assert.True(missing.Length == 0,
            "ControlCommandDispatcher 依赖的处理程序没有在 BuildHost() 中注册：" + string.Join(", ", missing));
    }

    private static string GetRepositoryPath(string relativePath) => Path.Combine(
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..")),
        relativePath);
}
