using ModularPipelines;

namespace Build.Modules.Versioning;

/// <summary>
/// A step of the feature release that only runs when <see cref="BumpFeatureVersionModule"/>
/// found something to release.
/// </summary>
[DependsOn<BumpFeatureVersionModule>]
public abstract class ReleaseStepModule<T> : Module<T>
{
    protected override void Configure(ModuleConfigurationBuilder builder) =>
        builder.WithSkipWhen(
            async (context, _) => !(await context.GetModule<BumpFeatureVersionModule>()).Value.ShouldRelease,
            "No changes since the last release");

    protected static async Task<FeatureRelease> GetReleaseAsync(IModuleContext context) =>
        (await context.GetModule<BumpFeatureVersionModule>()).Value;
}
