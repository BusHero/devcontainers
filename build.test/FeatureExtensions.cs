using System.Text.Json;

namespace build.test;

public static class FeatureExtensions
{
	public static Tag GetTag(
		this Feature feature,
		Version version) => new($"feature_{feature}_{version}");

	public static string GetRoot(
		this Feature feature,
		string projectRoot) => Path.Combine(projectRoot, "features", "src", feature);

	public static string GetConfig(
		this Feature featureName,
		string projectRoot)
		=> Path.Combine(featureName.GetRoot(projectRoot), "devcontainer-feature.json");

	public static string GetDocumentation(
		this Feature featureName,
		string projectRoot)
		=> Path.Combine(featureName.GetRoot(projectRoot), "README.md");

	public static string GetRelativePathToConfig(this Feature feature)
		=> Path.Combine("features", "src", feature, "devcontainer-feature.json");

	public static string GetRelativePathToDocumentation(this Feature feature)
		=> Path.Combine("features", "src", feature, "README.md");

	public static async Task<string?> GetVersion(
		this Feature feature,
		string projectRoot)
	{
		var featureConfig = feature.GetConfig(projectRoot);
		await using var fileStream = File.OpenRead(featureConfig);
		var document = await JsonDocument.ParseAsync(fileStream);

		return document.RootElement.GetProperty("version").GetString();
	}

	public static string CreateTempFile(
		this Feature feature,
		string root)
	{
		var path = Path.Combine(feature.GetRoot(root), $"tmp_{Guid.NewGuid():N}");

		using var _ = File.Create(path);

		return path;
	}
}
