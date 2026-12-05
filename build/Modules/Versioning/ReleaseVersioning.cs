namespace Build.Modules.Versioning;

/// <summary>What the release modules should do for one feature.</summary>
/// <param name="Feature">Feature id.</param>
/// <param name="Version">Version to release (already written to <c>devcontainer-feature.json</c>).</param>
/// <param name="ShouldRelease">
/// <c>false</c> when nothing touched the feature since its last release tag; the rest of the
/// release chain is then skipped.
/// </param>
public sealed record FeatureRelease(string Feature, Version Version, bool ShouldRelease)
{
    public string Tag => ReleaseVersioning.TagFor(Feature, Version);
}

public static class ReleaseVersioning
{
    public static string TagFor(string feature, Version version) => $"feature_{feature}_{version}";

    public static string TagPattern(string feature) => $"feature_{feature}*";

    public static string CommitMessage(string feature, Version version) => $"Release: feature {feature} {version}";

    /// <summary>
    /// Next version from the subjects of the commits since the last release:
    /// any <c>feat:</c> commit bumps the minor version, anything else bumps the patch version.
    /// </summary>
    public static Version NextVersion(Version current, IReadOnlyCollection<string> commitSubjects) =>
        commitSubjects.Any(subject => subject.StartsWith("feat:", StringComparison.Ordinal))
            ? new Version(current.Major, current.Minor + 1, 0)
            : new Version(current.Major, current.Minor, current.Build + 1);
}
