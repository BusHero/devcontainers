using Build.Infrastructure;
using Build.Settings;
using Microsoft.Extensions.Options;
using ModularPipelines;

namespace Build.Modules.Templates;

/// <summary>Runs the template's tests inside the container started by <see cref="BuildTemplateModule"/>.</summary>
[ModuleCategory(Categories.TestTemplate)]
[DependsOn<BuildTemplateModule>]
public sealed class TestTemplateModule(IOptions<PipelineSettings> settings, RepositoryLayout layout) : Module<CommandResult>
{
    protected override async Task<CommandResult> ExecuteAsync(IModuleContext context, CancellationToken cancellationToken) =>
        await context.RunInRootAsync(
            layout,
            "bash",
            [Path.Combine(layout.Scripts, "test.sh"), settings.Value.RequireTemplate()],
            cancellationToken);
}
