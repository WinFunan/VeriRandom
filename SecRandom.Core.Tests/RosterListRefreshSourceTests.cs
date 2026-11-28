namespace SecRandom.Core.Tests;

/// <summary>
///     Roster lists live in the SQLite roster database (<c>data/list/roll_call.srl</c>) since the v3.2.0 sync;
///     the per-profile <c>data/list/roll_call_list/*.json</c> directory is only a migration input. A main-page
///     dropdown that keeps scanning that directory can never show a newly created list.
/// </summary>
public sealed class RosterListRefreshSourceTests
{
    [Fact]
    public void RollCallListRefreshReadsTheRosterDatabase()
    {
        var source = File.ReadAllText(GetRepositoryPath("SecRandom/ViewModels/MainPages/RollCallPageViewModel.cs"));

        Assert.Contains("_profileCatalogManager.GetStudentListNames()", source, StringComparison.Ordinal);
        Assert.Contains("Utils.RosterDatabaseExtension", source, StringComparison.Ordinal);
        Assert.DoesNotContain("Directory.GetFiles(directory, \"*.json\")", source, StringComparison.Ordinal);
        Assert.DoesNotContain("Utils.GetDirectoryPath(\"list\", \"roll_call_list\"), \"*.json\"", source, StringComparison.Ordinal);
    }

    private static string GetRepositoryPath(string relativePath) => Path.Combine(
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..")),
        relativePath);
}
