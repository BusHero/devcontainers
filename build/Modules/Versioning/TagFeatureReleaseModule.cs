using Build.Infrastructure;
using ModularPipelines;

namespace Build.Modules.Versioning;

/// <summary>Tags the release commit with <c>feature_&lt;id&gt;_&lt;version&gt;</c>.</summary>
[ModuleCategory(Categories.ReleaseFeature)]
[DependsOn<CommitFeatureReleaseModule>]
public sealed class TagFeatureReleaseModule(RepositoryLayout layout) : ReleaseStepModule<string>
{
    protected override async Task<string> ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var release = await GetReleaseAsync(context);

        await context.GitAsync(layout, ["tag", release.Tag], cancellationToken);

        return release.Tag;
    }
}
