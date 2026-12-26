using System.Text.Json;
using Cake.Common;
using Cake.Common.Build;
using Cake.Common.Diagnostics;
using Cake.Common.IO;
using Cake.Core;
using Cake.Core.IO;
using Cake.Frosting;

internal sealed record BuildVersion(
    string MajorMinorPatch,
    string LegacySemVerPadded,
    string CommitsSinceVersionSourcePadded,
    string InformationalVersion)
{
    public string PackageVersion { get; init; } = "";
    public string? Tag { get; init; }
}

[TaskName("Clean")]
public sealed class CleanTask : FrostingTask<BuildContext>
{
    public override void Run(BuildContext context) =>
        context.CleanDirectory(context.Parameters.OutputDirectory);
}

[TaskName("Version")]
public sealed class VersionTask : FrostingTask<BuildContext>
{
    public override void Run(BuildContext context)
    {
        var root = context.State.RepositoryRootDirectory;
        var arguments = new ProcessArgumentBuilder()
            .Append("tool run dotnet-gitversion -- /output json");
        var output = context.RunTool("dotnet", arguments, root);
        var version = JsonSerializer.Deserialize<BuildVersion>(string.Join("\n", output))
            ?? throw new InvalidOperationException("GitVersion did not return version information.");

        var gitRef = context.BuildSystem().IsRunningOnGitHubActions
            ? context.EnvironmentVariable("GITHUB_REF")
            : null;
        var tag = gitRef is null
            ? context.RunTool("git", new ProcessArgumentBuilder().Append("tag --points-at HEAD"), root).FirstOrDefault()
            : gitRef.StartsWith("refs/tags/", StringComparison.Ordinal) ? gitRef["refs/tags/".Length..] : null;
        var branch = gitRef?.StartsWith("refs/heads/", StringComparison.Ordinal) == true
            ? gitRef["refs/heads/".Length..]
            : context.RunTool("git", new ProcessArgumentBuilder().Append("branch --show-current"), root)
                .FirstOrDefault();

        // Keep the existing NuGet version format (e.g. 7.0.0-beta0001).
        var untaggedRelease = tag is null && branch is not null &&
            (branch.StartsWith("release/", StringComparison.OrdinalIgnoreCase) ||
             branch.StartsWith("hotfix/", StringComparison.OrdinalIgnoreCase));
        context.Version = version with
        {
            PackageVersion = (untaggedRelease
                ? $"{version.LegacySemVerPadded}-{version.CommitsSinceVersionSourcePadded}"
                : version.LegacySemVerPadded).ToLowerInvariant(),
            Tag = tag,
        };
        context.Information("Building version {0}", context.Version.PackageVersion);
    }
}
