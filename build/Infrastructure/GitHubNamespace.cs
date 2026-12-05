using System.Text.RegularExpressions;

namespace Build.Infrastructure;

internal static partial class GitHubNamespace
{
    /// <summary>
    /// <c>owner/repo</c> from <c>GITHUB_REPOSITORY</c> (set by GitHub Actions) or from a git remote URL.
    /// </summary>
    public static string Resolve(string? remoteUrl)
    {
        var fromActions = Environment.GetEnvironmentVariable("GITHUB_REPOSITORY");
        if (!string.IsNullOrEmpty(fromActions))
        {
            return fromActions;
        }

        var match = RemotePattern().Match(remoteUrl ?? string.Empty);
        return match.Success
            ? $"{match.Groups["owner"].Value}/{match.Groups["repo"].Value}"
            : throw new InvalidOperationException($"Cannot read a GitHub owner/repo from remote '{remoteUrl}'.");
    }

    [GeneratedRegex(@"github\.com[:/](?<owner>[^/]+)/(?<repo>[^/]+?)(\.git)?/?$")]
    private static partial Regex RemotePattern();
}
