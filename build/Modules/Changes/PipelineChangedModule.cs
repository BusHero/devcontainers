using ModularPipelines;

namespace Build.Modules.Changes;

[ModuleCategory(Categories.Changes)]
[DependsOn<ChangedFilesModule>]
public sealed class PipelineChangedModule : Module<bool>
{
    protected override async Task<bool> ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var changedFiles = (await context.GetModule<ChangedFilesModule>()).Value.Files;

        return ChangeDetection.PipelineChanged(changedFiles);
    }
}
