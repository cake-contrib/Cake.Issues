using Cake.Common;
using Cake.Common.Diagnostics;
using Cake.Core;
using Cake.Core.IO;
using Cake.Frosting;

[TaskName("DotNet-Test")]
[IsDependentOn(typeof(CompileTask))]
public sealed class TestProjectsTask : FrostingTask<BuildContext>
{
    public override void Run(BuildContext context)
    {
        var root = context.State.RepositoryRootDirectory;
        var arguments = new ProcessArgumentBuilder()
            .Append("test --no-build")
            .AppendSwitchQuoted("--solution", " ", context.Solution)
            .AppendSwitchQuoted("--configuration", " ", context.BuildConfiguration)
            .AppendSwitchQuoted("--results-directory", " ", context.Coverage.Combine("coverlet").FullPath)
            .Append("--results-directory-layout per-module --no-artifact-post-processing")
            // Coverlet instruments the binaries in place.
            .Append("--max-parallel-test-modules 1 --coverlet");
        var exitCode = context.StartProcess("dotnet", new ProcessSettings
        {
            Arguments = arguments,
            WorkingDirectory = root,
        });
        if (exitCode != 0)
        {
            throw new InvalidOperationException($"dotnet test exited with code {exitCode}.");
        }

        if (context.GetCoverageReports().Count == 0)
        {
            throw new InvalidOperationException("No OpenCover results were generated.");
        }
    }
}

[TaskName("Generate-LocalCoverageReport")]
[IsDependentOn(typeof(TestProjectsTask))]
public sealed class GenerateCoverageTask : FrostingTask<BuildContext>
{
    public override bool ShouldRun(BuildContext context) => context.IsLocal;

    public override void Run(BuildContext context)
    {
        var reports = context.GetCoverageReports();
        var arguments = new ProcessArgumentBuilder()
            .Append("tool run reportgenerator --")
            .AppendSwitchQuoted("-reports", ":", string.Join(';', reports.Select(report => report.FullPath)))
            .AppendSwitchQuoted("-targetdir", ":", context.Coverage.FullPath);
        foreach (var line in context.RunTool("dotnet", arguments, context.State.RepositoryRootDirectory))
        {
            context.Information(line);
        }
    }
}

[TaskName("Test")]
[IsDependentOn(typeof(GenerateCoverageTask))]
public sealed class TestTask : FrostingTask<BuildContext>;
