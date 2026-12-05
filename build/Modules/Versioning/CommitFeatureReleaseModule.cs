using Build.Infrastructure;
using ModularPipelines;

namespace Build.Modules.Versioning;

/// <summary>Commits everything under the feature's folder as "Release Bot".</summary>
[ModuleCategory(Categories.ReleaseFeature)]
[DependsOn<GenerateFeatureReadmeModule>]
public sealed class CommitFeatureReleaseModule(RepositoryLayout layout) : ReleaseStepModule<string>
{
    private static readonly IReadOnlyDictionary<string, string?> ReleaseBot = new Dictionary<string, string?>
    {
        ["GIT_AUTHOR_NAME"] = "Release Bot",
        ["GIT_AUTHOR_EMAIL"] = "noreply@github.com",
        ["GIT_COMMITTER_NAME"] = "Release Bot",
        ["GIT_COMMITTER_EMAIL"] = "noreply@github.com",
    };

    protected override async Task<string> ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var release = await GetReleaseAsync(context);
        var featureRoot = layout.FeatureRoot(release.Feature);
        var message = ReleaseVersioning.CommitMessage(release.Feature, release.Version);

        await context.GitAsync(layout, ["add", featureRoot], cancellationToken);
        await context.GitAsync(
            layout,
            ["commit", "--include", featureRoot, "--message", message],
            cancellationToken,
            environment: ReleaseBot);

        return message;
    }
}
