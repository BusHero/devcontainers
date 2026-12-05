using ModularPipelines;
using ModularPipelines.Options;

namespace Build.Infrastructure;

internal static class ModuleContextExtensions
{
    /// <summary>Runs <c>git</c> in the repository root.</summary>
    public static Task<CommandResult> GitAsync(
        this IModuleContext context,
        RepositoryLayout layout,
        IReadOnlyList<string> arguments,
        CancellationToken cancellationToken,
        bool throwOnError = true,
        IReadOnlyDictionary<string, string?>? environment = null) =>
        context.Shell.RunAsync(
            "git",
            arguments,
            new CommandExecutionOptions
            {
                WorkingDirectory = layout.Root,
                ThrowOnNonZeroExitCode = throwOnError,
                EnvironmentVariables = environment,
            },
            cancellationToken);

    /// <summary>Runs a tool in the repository root and fails the module on a non-zero exit code.</summary>
    public static Task<CommandResult> RunInRootAsync(
        this IModuleContext context,
        RepositoryLayout layout,
        string tool,
        IReadOnlyList<string> arguments,
        CancellationToken cancellationToken) =>
        context.Shell.RunAsync(
            tool,
            arguments,
            new CommandExecutionOptions { WorkingDirectory = layout.Root },
            cancellationToken);

    public static IReadOnlyList<string> Lines(this CommandResult result) =>
        result.StandardOutput.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
