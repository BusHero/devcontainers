using Build.Settings;
using Microsoft.Extensions.Options;

namespace Build.Infrastructure;

/// <summary>Well-known paths inside the repository.</summary>
public sealed class RepositoryLayout(IOptions<PipelineSettings> settings)
{
    public string Root { get; } = settings.Value.RootDirectory is { Length: > 0 } root
        ? Path.GetFullPath(root)
        : FindRoot(Environment.CurrentDirectory);

    public string FeaturesRoot => Path.Combine(Root, "features");

    public string TemplatesRoot => Path.Combine(Root, "templates");

    public string Scripts => Path.Combine(Root, "scripts");

    public string FeatureRoot(string feature) => Path.Combine(FeaturesRoot, "src", feature);

    /// <summary>Repository-relative path with forward slashes, as git prints it.</summary>
    public static string RelativeFeatureRoot(string feature) => $"features/src/{feature}";

    public string FeatureDefinition(string feature) => Path.Combine(FeatureRoot(feature), "devcontainer-feature.json");

    public string FeatureReadme(string feature) => Path.Combine(FeatureRoot(feature), "README.md");

    public string FeatureNotes(string feature) => Path.Combine(FeatureRoot(feature), "Notes.md");

    public string FeatureTests(string feature) => Path.Combine(FeaturesRoot, "test", feature);

    public static string FindRoot(string startDirectory)
    {
        for (var directory = new DirectoryInfo(startDirectory); directory is not null; directory = directory.Parent)
        {
            var git = Path.Combine(directory.FullName, ".git");
            if (Directory.Exists(git) || File.Exists(git))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException(
            $"No git repository found above '{startDirectory}'. Pass --rootdirectory <path>.");
    }
}
