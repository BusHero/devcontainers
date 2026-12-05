using System.Text.Json;
using Build.Infrastructure;
using ModularPipelines;

namespace Build.Modules.Versioning;

/// <summary>Regenerates the feature's <c>README.md</c> from its <c>devcontainer-feature.json</c>.</summary>
[ModuleCategory(Categories.ReleaseFeature)]
public sealed class GenerateFeatureReadmeModule(RepositoryLayout layout) : ReleaseStepModule<string>
{
    private readonly ReadmeBuilder _readmeBuilder = new();

    protected override async Task<string> ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var release = await GetReleaseAsync(context);

        Feature definition;
        await using (var stream = File.OpenRead(layout.FeatureDefinition(release.Feature)))
        {
            definition = await JsonSerializer.DeserializeAsync<Feature>(stream, Converter.Settings, cancellationToken)
                         ?? throw new InvalidOperationException($"{layout.FeatureDefinition(release.Feature)} is empty");
        }

        var content = _readmeBuilder.Build(new Readme
        {
            Name = definition.Name,
            Description = definition.Description,
            Registry = "ghcr.io",
            Id = definition.Id,
            Version = definition.Version,
            Namespace = "bushero/devcontainers/features",
            Options = definition.Options?.Select(pair => MapOption(pair.Key, pair.Value)).ToList(),
            VsCodeExtensions = definition.GetVsCodeExtensions(),
            PathToAdditionalNotes = layout.FeatureNotes(release.Feature),
            PathToDevContainerDefinition = $"/{RepositoryLayout.RelativeFeatureRoot(release.Feature)}/devcontainer-feature.json",
        });

        var readmePath = layout.FeatureReadme(release.Feature);
        await File.WriteAllTextAsync(readmePath, content, cancellationToken);

        return readmePath;
    }

    private static Option MapOption(string key, FeatureOption option) => new()
    {
        Id = key,
        Type = Enum.GetName(option.Type) ?? "-",
        Description = option.Description,
        DefaultValue = option.Default.GetValue(),
    };
}
