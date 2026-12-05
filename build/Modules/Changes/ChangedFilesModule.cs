using Build.Infrastructure;
using Build.Settings;
using Microsoft.Extensions.Options;
using ModularPipelines;

namespace Build.Modules.Changes;

/// <summary>
/// Files that differ from <c>origin/main</c>, plus untracked files. With <c>--all true</c> git is
/// not consulted and every feature, template and the pipeline itself count as changed.
/// </summary>
[ModuleCategory(Categories.Changes)]
public sealed class ChangedFilesModule(IOptions<PipelineSettings> settings, RepositoryLayout layout)
    : Module<ChangedFiles>
{
    private const string RemoteMainBranch = "remotes/origin/main";

    protected override async Task<ChangedFiles> ExecuteAsync(
        IModuleContext context,
        CancellationToken cancellationToken)
    {
        if (settings.Value.All)
        {
            return ChangedFiles.Everything;
        }

        var changed = await context.GitAsync(layout, ["diff", RemoteMainBranch, "--name-only"], cancellationToken);
        var untracked = await context.GitAsync(layout, ["ls-files", "--exclude-standard", "--others"], cancellationToken);

        return new ChangedFiles([.. changed.Lines(), .. untracked.Lines()]);
    }
}

/// <summary>Changed repository-relative paths; <see cref="Files"/> is <c>null</c> when everything counts as changed.</summary>
public sealed record ChangedFiles(IReadOnlyCollection<string>? Files)
{
    public static ChangedFiles Everything { get; } = new((IReadOnlyCollection<string>?)null);
}
