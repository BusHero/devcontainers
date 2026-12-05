using Build.Infrastructure;
using ModularPipelines;

namespace Build.Modules.Templates;

/// <summary>Publishes every template under <c>templates/src</c> to GHCR.</summary>
[ModuleCategory(Categories.PublishTemplates)]
public sealed class PublishTemplatesModule(RepositoryLayout layout) : Module<CommandResult>
{
    protected override async Task<CommandResult> ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var remote = await context.GitAsync(layout, ["remote", "get-url", "origin"], cancellationToken, throwOnError: false);
        var gitHubNamespace = GitHubNamespace.Resolve(remote.StandardOutput.Trim());

        return await context.RunInRootAsync(
            layout,
            "devcontainer",
            ["templates", "publish", Path.Combine(layout.TemplatesRoot, "src"), "--namespace", $"{gitHubNamespace}/templates"],
            cancellationToken);
    }
}
