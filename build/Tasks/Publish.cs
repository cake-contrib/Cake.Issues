using System.Text.Json;
using System.Xml.Linq;
using Cake.Codecov;
using Cake.Common;
using Cake.Common.Build;
using Cake.Common.Diagnostics;
using Cake.Common.IO;
using Cake.Common.Tools.DotNet;
using Cake.Common.Tools.DotNet.NuGet.Push;
using Cake.Core;
using Cake.Core.IO;
using Cake.Frosting;

[TaskName("Upload-Codecov-Report")]
[IsDependentOn(typeof(TestProjectsTask))]
public sealed class PublishCoverageTask : FrostingTask<BuildContext>
{
    public override bool ShouldRun(BuildContext context) =>
        Publishing.IsMainGitHubBuild(context) &&
        !string.IsNullOrWhiteSpace(context.EnvironmentVariable("CODECOV_REPO_TOKEN"));

    public override void Run(BuildContext context)
    {
        // Upload only .NET 11 coverage; uploading both frameworks exceeds Codecov's file limit.
        var files = context.GetCoverageReports("net11.0");
        if (files.Count == 0)
        {
            throw new InvalidOperationException("No .NET 11 OpenCover reports were generated.");
        }

        context.Codecov(new CodecovSettings
        {
            Files = files.Select(file => file.FullPath),
            NonZero = true,
            Token = context.EnvironmentVariable("CODECOV_REPO_TOKEN"),
        });
    }
}

[TaskName("Publish-PreRelease-Packages")]
[IsDependentOn(typeof(DefaultTask))]
public sealed class PublishPrereleasePackagesTask : FrostingTask<BuildContext>
{
    public override bool ShouldRun(BuildContext context) =>
        Publishing.CanPublish(context) && !Publishing.IsTagPush(context);

    public override void Run(BuildContext context)
    {
        Publishing.Push(context, "AZURE");
        Publishing.Push(context, "GPR");
    }
}

[TaskName("Publish-Release-Packages")]
[IsDependentOn(typeof(DefaultTask))]
public sealed class PublishReleasePackagesTask : FrostingTask<BuildContext>
{
    public override bool ShouldRun(BuildContext context) =>
        Publishing.CanPublish(context) && Publishing.IsTagPush(context);

    public override void Run(BuildContext context) => Publishing.Push(context, "NUGET");
}

[TaskName("Publish-GitHub-Release")]
[IsDependentOn(typeof(DefaultTask))]
public sealed class PublishGitHubReleaseTask : FrostingTask<BuildContext>
{
    public override bool ShouldRun(BuildContext context) =>
        Publishing.CanPublish(context) && Publishing.IsTagPush(context);

    public override void Run(BuildContext context)
    {
        var token = context.EnvironmentVariable("GITHUB_PAT");
        if (string.IsNullOrWhiteSpace(token))
        {
            context.Warning("Skipping GitHub release assets because GITHUB_PAT is not configured.");
            return;
        }

        var upload = new ProcessArgumentBuilder()
            .Append("release upload")
            .AppendQuoted(context.Version.Tag!)
            .Append("--repo").Append(Publishing.Repository)
            .Append("--clobber");
        foreach (var package in context.GetFiles($"{context.Packages}/*.nupkg"))
        {
            upload.AppendQuoted(package.FullPath);
        }

        RunGitHub(context, token, upload);

        if (!context.Version.Tag!.Contains('-'))
        {
            var milestones = new ProcessArgumentBuilder()
                .Append("api --paginate")
                .AppendQuoted($"repos/{Publishing.Repository}/milestones?state=open&per_page=100")
                .AppendSwitchQuoted("--jq", " ",
                    $".[] | select(.title == {JsonSerializer.Serialize(context.Version.MajorMinorPatch)}) | .number");
            foreach (var number in RunGitHub(context, token, milestones))
            {
                if (!int.TryParse(number, out var milestone))
                {
                    throw new InvalidOperationException($"Unexpected milestone number: {number}");
                }

                RunGitHub(context, token, new ProcessArgumentBuilder()
                    .Append($"api --method PATCH repos/{Publishing.Repository}/milestones/{milestone} -f state=closed"));
            }
        }
    }

    private static string[] RunGitHub(BuildContext context, string token, ProcessArgumentBuilder arguments) =>
        context.RunTool("gh", arguments, context.State.RepositoryRootDirectory,
            new Dictionary<string, string> { ["GH_TOKEN"] = token });
}

internal static class Publishing
{
    public const string Repository = "cake-contrib/Cake.Issues";

    public static bool IsMainGitHubBuild(BuildContext context) =>
        context.BuildSystem().IsRunningOnGitHubActions &&
        string.Equals(context.EnvironmentVariable("GITHUB_REPOSITORY"), Repository, StringComparison.OrdinalIgnoreCase);

    public static bool CanPublish(BuildContext context) =>
        IsMainGitHubBuild(context) &&
        context.Environment.Platform.Family == PlatformFamily.Linux &&
        context.EnvironmentVariable("GITHUB_EVENT_NAME") == "push";

    public static bool IsTagPush(BuildContext context) =>
        context.EnvironmentVariable("GITHUB_REF")?.StartsWith("refs/tags/", StringComparison.Ordinal) == true;

    public static void Push(BuildContext context, string name)
    {
        var source = context.EnvironmentVariable($"{name}_SOURCE");
        if (string.IsNullOrWhiteSpace(source))
        {
            return;
        }

        var apiKey = context.EnvironmentVariable($"{name}_API_KEY");
        var user = context.EnvironmentVariable($"{name}_USER");
        var password = context.EnvironmentVariable($"{name}_PASSWORD");
        var environment = new Dictionary<string, string>();
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(password))
            {
                context.Warning("Skipping {0} package publishing because credentials are not configured.", name);
                return;
            }

            environment[$"NuGetPackageSourceCredentials_{name}"] = $"Username={user};Password={password}";
            if (name == "AZURE")
            {
                // Azure Artifacts requires an API-key header even with basic authentication.
                apiKey = "AzureArtifacts";
            }
        }

        var config = context.Parameters.OutputDirectory.CombineWithFilePath($"NuGet.{name}.Config");
        new XDocument(new XElement("configuration",
            new XElement("packageSources", new XElement("clear"),
                new XElement("add", new XAttribute("key", name), new XAttribute("value", source)))))
            .Save(config.FullPath);
        try
        {
            foreach (var package in context.GetFiles($"{context.Packages}/*.nupkg"))
            {
                context.DotNetNuGetPush(package, new DotNetNuGetPushSettings
                {
                    Source = name,
                    ApiKey = apiKey,
                    SkipDuplicate = true,
                    EnvironmentVariables = environment,
                    ArgumentCustomization = args => args.AppendSwitchQuoted("--configfile", " ", config.FullPath),
                });
            }
        }
        finally
        {
            context.DeleteFile(config);
        }
    }
}
