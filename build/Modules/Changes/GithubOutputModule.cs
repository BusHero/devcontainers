using System.Text;
using System.Text.Json;
using Build.Settings;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ModularPipelines;

namespace Build.Modules.Changes;

/// <summary>
/// Writes the detected changes as GitHub Actions step outputs:
/// <c>features</c> and <c>templates</c> (JSON arrays, omitted when empty) and
/// <c>pipelineChanged</c> (<c>true</c>/<c>false</c>).
/// </summary>
[ModuleCategory(Categories.Changes)]
[DependsOn<ChangedFeaturesModule>]
[DependsOn<ChangedTemplatesModule>]
[DependsOn<PipelineChangedModule>]
public sealed class GithubOutputModule(IOptions<PipelineSettings> settings) : Module<IReadOnlyDictionary<string, string>>
{
    protected override async Task<IReadOnlyDictionary<string, string>> ExecuteAsync(
        IModuleContext context,
        CancellationToken cancellationToken)
    {
        var features = (await context.GetModule<ChangedFeaturesModule>()).Value;
        var templates = (await context.GetModule<ChangedTemplatesModule>()).Value;
        var pipelineChanged = (await context.GetModule<PipelineChangedModule>()).Value;

        var outputs = new Dictionary<string, string>();
        if (features.Count > 0)
        {
            outputs["features"] = JsonSerializer.Serialize(features);
        }

        if (templates.Count > 0)
        {
            outputs["templates"] = JsonSerializer.Serialize(templates);
        }

        outputs["pipelineChanged"] = pipelineChanged ? "true" : "false";

        foreach (var (name, value) in outputs)
        {
            context.Logger.LogInformation("{Name}={Value}", name, value);
        }

        var outputFile = settings.Value.GithubOutput ?? Environment.GetEnvironmentVariable("GITHUB_OUTPUT");
        if (string.IsNullOrEmpty(outputFile))
        {
            context.Logger.LogWarning("GITHUB_OUTPUT is not set; outputs were only logged.");
            return outputs;
        }

        var content = new StringBuilder();
        foreach (var (name, value) in outputs)
        {
            content.Append(name).Append('=').Append(value).Append('\n');
        }

        await File.AppendAllTextAsync(outputFile, content.ToString(), cancellationToken);

        return outputs;
    }
}
