using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SecRandom.Core.Abstraction.Services;
using SecRandom.Core.Enums;
using SecRandom.Core.Enums.Configs;
using SecRandom.Core.Models.Linkage;
using SecRandom.Core.Services;
using SecRandom.Core.Services.Config;
using SecRandom.Core.Services.Profiles;
using SecRandom.Shared;
using SecRandom.Shared.Models.Profile;

namespace SecRandom.Core.Tests;

public sealed class CourseHistoryIsolationTests : IDisposable
{
    private readonly string _dataRoot = Path.Combine(Path.GetTempPath(), "SecRandom", "course-isolation-tests", Guid.NewGuid().ToString("N"));

    public CourseHistoryIsolationTests()
    {
        ResetDataRootForTests();
        ConfigureDataRootForTests(_dataRoot);
    }

    [Fact]
    public void MigrationCreatesACourseGroupAndMovesOnlyUngroupedRecords()
    {
        using var provider = CreateProvider();
        var profile = provider.GetRequiredService<IProfileService>();
        var student = new Student { Name = "Ada", RecordId = Guid.NewGuid() };
        profile.CurrentStudentList!.Students.Add(student);
        profile.SaveProfile();
        profile.RecordStudentHistory([student], DateTime.Now, 1, courseName: "数学");

        var groups = provider.GetRequiredService<IHistoryGroupCatalog>();
        var result = groups.MigrateCourseGroups(
            HistoryGroupKind.RollCall,
            new Dictionary<string, string>(StringComparer.Ordinal) { ["数学"] = "数学" });

        Assert.Null(result.Error);
        var item = profile.CurrentStudentHistory!.Students.Values.SelectMany(history => history.Histories).Single();
        Assert.Equal("数学", item.HistoryGroup);
        Assert.Contains("数学", groups.GetGroupNames(HistoryGroupKind.RollCall));
    }

    [Fact]
    public void MigrationUsesAnExplicitTargetButLeavesAManualGroupAlone()
    {
        using var provider = CreateProvider();
        var profile = provider.GetRequiredService<IProfileService>();
        var manual = new Student { Name = "Manual", RecordId = Guid.NewGuid() };
        var ungrouped = new Student { Name = "Ungrouped", RecordId = Guid.NewGuid() };
        profile.CurrentStudentList!.Students.Add(manual);
        profile.CurrentStudentList!.Students.Add(ungrouped);
        profile.SaveProfile();
        profile.RecordStudentHistory([manual], DateTime.Now, 1, courseName: "数学", historyGroup: "手工组");
        profile.RecordStudentHistory([ungrouped], DateTime.Now, 1, courseName: "数学");

        var groups = provider.GetRequiredService<IHistoryGroupCatalog>();
        var result = groups.MigrateCourseGroups(
            HistoryGroupKind.RollCall,
            new Dictionary<string, string>(StringComparer.Ordinal) { ["数学"] = "数学专用" });

        Assert.Null(result.Error);
        var items = profile.CurrentStudentHistory!.Students.Values
            .SelectMany(history => history.Histories)
            .ToDictionary(item => item.RecordName, item => item.HistoryGroup);
        Assert.Equal("手工组", items["Manual"]);
        Assert.Equal("数学专用", items["Ungrouped"]);
        Assert.Contains("数学专用", groups.GetGroupNames(HistoryGroupKind.RollCall));
    }

    [Fact]
    public void CommitWritesTheCourseGroupOrItsExplicitMapping()
    {
        using var provider = CreateProvider();
        var config = provider.GetRequiredService<MainConfigHandler>();
        config.Data.General.HistoryGroups.LegacyCourseIsolationEnabled = true;
        config.Data.LinkageSettings.DataSource = LinkageDataSource.Cses;
        config.Data.LinkageSettings.CourseRosterBindings =
        [
            new CourseRosterBinding { DataSource = LinkageDataSource.Cses, CourseName = "数学" },
            new CourseRosterBinding
            {
                DataSource = LinkageDataSource.Cses,
                CourseName = "语文",
                HistoryGroup = "语文专用"
            }
        ];

        var profile = provider.GetRequiredService<IProfileService>();
        var math = new Student { Name = "Math", RecordId = Guid.NewGuid() };
        var chinese = new Student { Name = "Chinese", RecordId = Guid.NewGuid() };
        profile.CurrentStudentList!.Students.Add(math);
        profile.CurrentStudentList!.Students.Add(chinese);
        profile.SaveProfile();

        var commits = provider.GetRequiredService<IDrawCommitService>();
        commits.CommitStudentDraw(new StudentDrawCommit(
            [math], DateTime.Now, 1, profile.StudentListConfig!.Name,
            CourseName: "数学", RecordGroup: string.Empty));
        commits.CommitStudentDraw(new StudentDrawCommit(
            [chinese], DateTime.Now, 1, profile.StudentListConfig!.Name,
            CourseName: "语文", RecordGroup: string.Empty));

        var items = profile.CurrentStudentHistory!.Students.Values
            .SelectMany(history => history.Histories)
            .ToDictionary(item => item.RecordName, item => item.HistoryGroup);
        Assert.Equal("数学", items["Math"]);
        Assert.Equal("语文专用", items["Chinese"]);
    }

    private static ServiceProvider CreateProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.None));
        services.AddCoreRuntimeServices();
        return TestProfiles.Ensure(services.BuildServiceProvider());
    }

    public void Dispose()
    {
        ResetDataRootForTests();
        if (Directory.Exists(_dataRoot))
            Directory.Delete(_dataRoot, recursive: true);
    }

    private static void ConfigureDataRootForTests(string dataRoot) =>
        GetUtilsMethod("ConfigureDataRoot").Invoke(null, [dataRoot]);

    private static void ResetDataRootForTests() =>
        GetUtilsMethod("ResetDataRootForTests").Invoke(null, null);

    private static MethodInfo GetUtilsMethod(string name) =>
        typeof(Utils).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException($"Utils.{name} was not found.");
}
