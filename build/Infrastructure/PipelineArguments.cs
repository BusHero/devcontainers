namespace Build.Infrastructure;

internal static class PipelineArguments
{
    private static readonly string[] Selectors =
    [
        "--categories", "--module", "--tags",
        "--help", "-h", "--list-modules", "--dry-run", "--validate", "--graph",
    ];

    public const string Usage =
        """
        Select what to run with --categories or --module, for example:

          dotnet run --project build -- --categories changes --all true
          dotnet run --project build -- --categories test-feature --feature bash
          dotnet run --project build -- --categories test-template --template texlive-alpine
          dotnet run --project build -- --categories release-feature --feature bash
          dotnet run --project build -- --categories publish-features
          dotnet run --project build -- --categories publish-templates
          dotnet run --project build -- --module BumpFeatureVersionModule --feature bash

        Categories: changes, test-feature, test-template, release-feature, publish-features, publish-templates.
        Run with --list-modules to see every module and --help for all ModularPipelines options.
        """;

    public static bool HasSelection(IEnumerable<string> args) =>
        args
            .TakeWhile(arg => arg != "--")
            .Any(arg => Selectors.Any(selector => arg == selector || arg.StartsWith(selector + "=", StringComparison.Ordinal)));
}
