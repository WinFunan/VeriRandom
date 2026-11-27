using Microsoft.Extensions.DependencyInjection;
using SecRandom.Core.Abstraction.Services;

namespace SecRandom.Core.Tests;

/// <summary>
///     Shared profile setup for tests that need an active roll-call list and prize pool.
///     Upstream's profile service no longer invents a default list on a first run, so a test
///     that drives draw/commit APIs must create one explicitly, exactly like the OOBE does.
/// </summary>
internal static class TestProfiles
{
    public const string RollCallList = "default";
    public const string PrizePool = "default";

    public static ServiceProvider Ensure(ServiceProvider provider)
    {
        var profile = provider.GetRequiredService<IProfileService>();
        if (profile.StudentListConfig is null)
            profile.LoadStudentProfile(RollCallList);
        if (profile.PrizeListConfig is null)
            profile.LoadPrizeProfile(PrizePool);
        return provider;
    }
}
