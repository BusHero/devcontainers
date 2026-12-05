using Build.Infrastructure;
using ModularPipelines;

namespace Build.Modules.Versioning;

/// <summary>Pushes the current branch and the release tag to <c>origin</c>.</summary>
[ModuleCategory(Categories.ReleaseFeature)]
[DependsOn<TagFeatureReleaseModule>]
public sealed class PushFeatureReleaseModule(RepositoryLayout layout) : ReleaseStepModule<string>
{
    protected override async Task<string> ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var release = await GetReleaseAsync(context);
        var branch = (await context.GitAsync(layout, ["branch", "--show-current"], cancellationToken)).StandardOutput.Trim();

        await context.GitAsync(layout, ["push", "--set-upstream", "origin", branch], cancellationToken);
        await context.GitAsync(layout, ["push", "origin", release.Tag], cancellationToken);

        return branch;
    }
}
