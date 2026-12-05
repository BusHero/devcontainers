using Build.Infrastructure;
using Build.Modules;
using Build.Modules.Changes;
using Build.Modules.Features;
using Build.Modules.Versioning;
using Build.Modules.Templates;
using Build.Settings;
using Microsoft.Extensions.DependencyInjection;
using ModularPipelines;

// Without a selector ModularPipelines would run every registered module, publishing and pushing
// included, so require one explicitly.
if (!PipelineArguments.HasSelection(args))
{
    Console.Error.WriteLine(PipelineArguments.Usage);
    return 2;
}

var builder = Pipeline.CreateBuilder(args);

builder.Services.Configure<PipelineSettings>(builder.Configuration);
builder.Services.AddSingleton<RepositoryLayout>();

builder
    // --categories changes
    .AddModule<ChangedFilesModule>()
    .AddModule<ChangedFeaturesModule>()
    .AddModule<ChangedTemplatesModule>()
    .AddModule<PipelineChangedModule>()
    .AddModule<GithubOutputModule>()
    // --categories test-feature / publish-features
    .AddModule<TestFeatureModule>()
    .AddModule<PublishFeaturesModule>()
    // --categories test-template / publish-templates
    .AddModule<BuildTemplateModule>()
    .AddModule<TestTemplateModule>()
    .AddModule<PublishTemplatesModule>()
    // --categories release-feature
    .AddModule<BumpFeatureVersionModule>()
    .AddModule<GenerateFeatureReadmeModule>()
    .AddModule<CommitFeatureReleaseModule>()
    .AddModule<TagFeatureReleaseModule>()
    .AddModule<PushFeatureReleaseModule>();

try
{
    await builder.RunAsync();
    return 0;
}
catch (Exception exception)
{
    // The pipeline summary (with the failing module's details) has already been printed.
    Console.Error.WriteLine($"Pipeline failed: {exception.Message}");
    return 1;
}
