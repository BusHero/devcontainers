namespace Build.Modules.Changes;

/// <summary>Pure helpers that map changed paths to the things CI should test.</summary>
public static class ChangeDetection
{
    /// <summary>
    /// Names of the sub-directories of <paramref name="sourceRoot"/> (repository-relative, e.g.
    /// <c>features/src</c>) that contain at least one changed file. <paramref name="changedFiles"/>
    /// of <c>null</c> means "everything changed".
    /// </summary>
    public static IReadOnlyList<string> ChangedItems(
        IEnumerable<string> candidates,
        string sourceRoot,
        IReadOnlyCollection<string>? changedFiles) =>
        candidates
            .Where(name => changedFiles is null
                           || changedFiles.Any(file => file.StartsWith($"{sourceRoot}/{name}/", StringComparison.Ordinal)))
            .Order(StringComparer.Ordinal)
            .ToList();

    /// <summary>Whether the pipeline itself (its code, tests or SDK pin) changed.</summary>
    public static bool PipelineChanged(IReadOnlyCollection<string>? changedFiles) =>
        changedFiles is null
        || changedFiles.Any(file => file.StartsWith("build/", StringComparison.Ordinal)
                                    || file.StartsWith("build.test/", StringComparison.Ordinal)
                                    || file is "global.json");
}
