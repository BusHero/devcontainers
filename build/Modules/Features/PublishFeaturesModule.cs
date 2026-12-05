using Build.Infrastructure;
using ModularPipelines;

namespace Build.Modules.Features;

/// <summary>Publishes every feature under <c>features/src</c> to GHCR.</summary>
[ModuleCategory(Categories.PublishFeatures)]
public sealed class PublishFeaturesModule(RepositoryLayout layout) : Module<CommandResult>
{
    protected override async Task<CommandResult> ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var remote = await context.GitAsync(layout, ["remote", "get-url", "origin"], cancellationToken, throwOnError: false);
        var gitHubNamespace = GitHubNamespace.Resolve(remote.StandardOutput.Trim());

        return await context.RunInRootAsync(
            layout,
            "devcontainer",
            ["features", "publish", Path.Combine(layout.FeaturesRoot, "src"), "--namespace", $"{gitHubNamespace}/features"],
            cancellationToken);
    }
}
