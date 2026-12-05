using Build.Infrastructure;
using Build.Settings;
using Microsoft.Extensions.Options;
using ModularPipelines;

namespace Build.Modules.Templates;

/// <summary>Applies <c>--template</c> to a temporary workspace and brings its dev container up.</summary>
[ModuleCategory(Categories.TestTemplate)]
public sealed class BuildTemplateModule(IOptions<PipelineSettings> settings, RepositoryLayout layout) : Module<CommandResult>
{
    protected override async Task<CommandResult> ExecuteAsync(IModuleContext context, CancellationToken cancellationToken) =>
        await context.RunInRootAsync(
            layout,
            "bash",
            [Path.Combine(layout.Scripts, "build.sh"), settings.Value.RequireTemplate()],
            cancellationToken);
}
