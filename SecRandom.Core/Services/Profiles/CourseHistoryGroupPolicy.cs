namespace SecRandom.Core.Services.Profiles;

/// <summary>
///     Resolves the effective history record group when the legacy course-isolated history compatibility
///     switch is on.
/// </summary>
/// <remarks>
///     <para>
///         The compatibility mode treats a course as a record group: a draw reads and writes that course's
///         group unless the caller explicitly selected another group. A course mapping row may designate a
///         different group, which wins over the course name; an explicit page selection still wins over both.
///     </para>
///     <para>
///         The resolver is deliberately pure and shared by the verification reader and the commit writer. If the
///         two sides use different rules the proof would describe a different history slice than the one the
///         records were stamped into.
///     </para>
/// </remarks>
public static class CourseHistoryGroupPolicy
{
    /// <summary>Returns the group the weights and proof should read, preserving the caller's null semantics when off.</summary>
    public static string? ResolveReadGroup(
        string? requestedGroup,
        string? courseName,
        string? designatedGroup,
        bool enabled)
    {
        if (!enabled || string.IsNullOrWhiteSpace(courseName))
            return requestedGroup;

        if (!string.IsNullOrWhiteSpace(requestedGroup))
            return requestedGroup;

        return ResolveCourseGroup(courseName, designatedGroup) ?? requestedGroup;
    }

    /// <summary>Returns the marker new records should be written with; never null.</summary>
    public static string ResolveWriteGroup(
        string? configuredGroup,
        string? courseName,
        string? designatedGroup,
        bool enabled)
    {
        if (!enabled || string.IsNullOrWhiteSpace(courseName))
            return configuredGroup ?? string.Empty;

        if (!string.IsNullOrWhiteSpace(configuredGroup))
            return configuredGroup;

        return ResolveCourseGroup(courseName, designatedGroup) ?? string.Empty;
    }

    private static string? ResolveCourseGroup(string courseName, string? designatedGroup)
    {
        if (HistoryGroupName.TryValidate(designatedGroup, out var designated))
            return designated;

        return HistoryGroupName.TryValidate(courseName, out var courseGroup)
            ? courseGroup
            : null;
    }
}
