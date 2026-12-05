using Build.Infrastructure;
using ModularPipelines;

namespace Build.Modules.Changes;

[ModuleCategory(Categories.Changes)]
[DependsOn<ChangedFilesModule>]
public sealed class ChangedTemplatesModule(RepositoryLayout layout) : Module<IReadOnlyList<string>>
{
    protected override async Task<IReadOnlyList<string>> ExecuteAsync(
        IModuleContext context,
        CancellationToken cancellationToken)
    {
        var changedFiles = (await context.GetModule<ChangedFilesModule>()).Value.Files;
        var templates = Directory.GetDirectories(Path.Combine(layout.TemplatesRoot, "src")).Select(Path.GetFileName).OfType<string>();

        return ChangeDetection.ChangedItems(templates, "templates/src", changedFiles);
    }
}
