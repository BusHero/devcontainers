using System.Text.Json;
using System.Text.Json.Nodes;
using Build.Infrastructure;
using Build.Settings;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ModularPipelines;

namespace Build.Modules.Versioning;

/// <summary>
/// Bumps the version in <c>devcontainer-feature.json</c> from the commits that touched the
/// feature since its last <c>feature_&lt;id&gt;_&lt;version&gt;</c> tag.
/// With no previous tag the current version is released unchanged.
/// </summary>
[ModuleCategory(Categories.ReleaseFeature)]
public sealed class BumpFeatureVersionModule(IOptions<PipelineSettings> settings, RepositoryLayout layout)
    : Module<FeatureRelease>
{
    private static readonly JsonSerializerOptions WriteOptions = new() { WriteIndented = true };

    protected override async Task<FeatureRelease> ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var feature = settings.Value.RequireFeature();
        var definitionPath = layout.FeatureDefinition(feature);

        var document = JsonNode.Parse(await File.ReadAllTextAsync(definitionPath, cancellationToken))
                       ?? throw new InvalidOperationException($"{definitionPath} is not a valid json document");
        var version = new Version(document["version"]!.GetValue<string>());
        context.Logger.LogInformation("Current version: {Version}", version);

        var describe = await context.GitAsync(
            layout,
            ["describe", "--abbrev=0", "--tags", "--match", ReleaseVersioning.TagPattern(feature)],
            cancellationToken,
            throwOnError: false);
        var latestTag = describe.ExitCode == 0 ? describe.StandardOutput.Trim() : string.Empty;
        if (latestTag.Length == 0)
        {
            context.Logger.LogWarning("No previous release tag for {Feature}; releasing {Version} as is", feature, version);
            return new FeatureRelease(feature, version, ShouldRelease: true);
        }

        var log = await context.GitAsync(
            layout,
            ["log", "--no-merges", "--format=%s", $"{latestTag}..HEAD", "--", RepositoryLayout.RelativeFeatureRoot(feature)],
            cancellationToken);
        var subjects = log.Lines();
        if (subjects.Count == 0)
        {
            context.Logger.LogInformation("No changes to {Feature} since {Tag}", feature, latestTag);
            return new FeatureRelease(feature, version, ShouldRelease: false);
        }

        var next = ReleaseVersioning.NextVersion(version, subjects);
        context.Logger.LogInformation("New version: {Version}", next);

        document["version"] = next.ToString();
        await File.WriteAllTextAsync(definitionPath, document.ToJsonString(WriteOptions), cancellationToken);

        return new FeatureRelease(feature, next, ShouldRelease: true);
    }
}
