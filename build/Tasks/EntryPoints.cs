using Cake.Common;
using Cake.Core.IO;
using Cake.Frosting;

[TaskName("Default")]
[IsDependentOn(typeof(PackageTask))]
[IsDependentOn(typeof(IssuesTask))]
public sealed class DefaultTask : FrostingTask<BuildContext>;

[TaskName("CI")]
[IsDependentOn(typeof(DefaultTask))]
[IsDependentOn(typeof(PublishCoverageTask))]
[IsDependentOn(typeof(PublishPrereleasePackagesTask))]
[IsDependentOn(typeof(PublishReleasePackagesTask))]
[IsDependentOn(typeof(PublishGitHubReleaseTask))]
public sealed class CiTask : FrostingTask<BuildContext>;

[TaskName("Install-WebsiteDependencies")]
public sealed class InstallWebsiteDependenciesTask : FrostingTask<BuildContext>
{
    public override void Run(BuildContext context) =>
        WebsiteTask.RunInDocs(context, "pip", "install -r requirements.txt");
}

[TaskName("Website")]
[IsDependentOn(typeof(InstallWebsiteDependenciesTask))]
public sealed class WebsiteTask : FrostingTask<BuildContext>
{
    public override void Run(BuildContext context) => RunInDocs(context, "zensical", "serve");

    internal static void RunInDocs(BuildContext context, string executable, string arguments)
    {
        var exitCode = context.StartProcess(executable, new ProcessSettings
        {
            Arguments = arguments,
            WorkingDirectory = context.State.RepositoryRootDirectory.Combine("docs"),
        });
        if (exitCode != 0)
        {
            throw new InvalidOperationException($"{executable} exited with code {exitCode}.");
        }
    }
}
