using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SecRandom.Core.Abstraction.Services;
using SecRandom.Core.Enums;
using SecRandom.Core.Enums.Configs;
using SecRandom.Core.Models.Linkage;
using SecRandom.Core.Services.Config;
using SecRandom.Core.Services.Linkage;
using SecRandom.Core.Services.Profiles;

namespace SecRandom.Services.Linkage;

/// <summary>
///     One-shot migration for the legacy course-isolated history compatibility switch.
/// </summary>
/// <remarks>
///     The switch only changes future reads/writes through <see cref="CourseHistoryGroupPolicy" />; old records
///     need this migration to acquire their course group. It creates a group for every known course (configured
///     mappings, current linkage catalog, and courses already present on records) and moves only records that
///     carry no group marker. It must run on the UI thread because it mutates the loaded history models before
///     saving them.
/// </remarks>
public sealed class CourseHistoryIsolationService(
    MainConfigHandler configHandler,
    CourseRosterMappingService mappingService,
    CourseRosterCourseCatalog courseCatalog,
    IHistoryGroupCatalog historyGroups,
    ILogger<CourseHistoryIsolationService> logger)
{
    public bool IsEnabled => configHandler.Data.General.HistoryGroups.LegacyCourseIsolationEnabled;

    public async Task<CourseHistoryIsolationMigrationResult> ApplyAsync(CancellationToken cancellationToken = default)
    {
        if (!IsEnabled)
            return new CourseHistoryIsolationMigrationResult(false, 0, 0, 0);

        var targets = BuildExplicitTargets();
        var settings = configHandler.Data.EffectiveLinkageSettings;
        if (settings.DataSource != LinkageDataSource.Off)
        {
            try
            {
                var sourceCourses = await courseCatalog.GetCourseNamesAsync(settings.DataSource, cancellationToken)
                    .ConfigureAwait(true);
                foreach (var course in sourceCourses)
                    AddTarget(targets, course);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                // The linkage source may be offline; history courses and configured mappings still migrate.
                logger.LogWarning(exception, "读取课程目录失败，课程隔离迁移只使用已配置与历史中的课程。");
            }
        }

        var rollCall = historyGroups.MigrateCourseGroups(HistoryGroupKind.RollCall, targets);
        var lottery = historyGroups.MigrateCourseGroups(HistoryGroupKind.Lottery, targets);
        var error = rollCall.Error ?? lottery.Error;
        return new CourseHistoryIsolationMigrationResult(
            true,
            rollCall.CreatedGroups + lottery.CreatedGroups,
            rollCall.MovedRecords + lottery.MovedRecords,
            rollCall.SkippedCourseNames + lottery.SkippedCourseNames,
            error);
    }

    private Dictionary<string, string> BuildExplicitTargets()
    {
        var targets = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var binding in mappingService.Bindings ?? [])
            AddTarget(targets, binding.CourseName, binding.HistoryGroup);
        return targets;
    }

    private static void AddTarget(
        IDictionary<string, string> targets,
        string? courseName,
        string? designatedGroup = null)
    {
        if (!HistoryGroupName.TryValidate(courseName, out var course))
            return;

        if (HistoryGroupName.TryValidate(designatedGroup, out var designated))
            targets[course] = designated;
        else
            targets.TryAdd(course, course);
    }
}

/// <summary>Combined outcome of the roll-call and lottery migration.</summary>
public sealed record CourseHistoryIsolationMigrationResult(
    bool Applied,
    int CreatedGroups,
    int MovedRecords,
    int SkippedCourseNames,
    string? Error = null);
