using Cake.Common;
using Cake.Common.Build;
using Cake.Common.IO;
using Cake.Core;
using Cake.Core.IO;

public sealed class BuildContext(ICakeContext context) : IssuesContext<IssuesParameters, IssuesState>(context)
{
    public string BuildConfiguration { get; } = context.Argument("configuration", "Release");

    public DirectoryPath Source => State.RepositoryRootDirectory.Combine("src");
    public string Solution => Source.CombineWithFilePath("Cake.Issues.slnx").FullPath;
    public DirectoryPath Coverage => Parameters.OutputDirectory.Combine("TestCoverage");
    public DirectoryPath Packages => Parameters.OutputDirectory.Combine("Packages").Combine("NuGet");

    public bool IsLocal => this.BuildSystem().IsLocalBuild;

    internal BuildVersion Version { get; set; } = null!;

    internal FilePathCollection GetCoverageReports(string? framework = null) =>
        this.GetFiles(framework is null
            ? $"{Coverage}/coverlet/**/coverage.opencover.*.xml"
            : $"{Coverage}/coverlet/**/{framework}*/coverage.opencover.*.xml");

    protected override IssuesParameters CreateIssuesParameters()
    {
        var parameters = new IssuesParameters
        {
            OutputDirectory = Environment.WorkingDirectory.Combine("BuildArtifacts"),
        };
        parameters.BuildBreaking.ShouldFailBuildOnIssues = true;
        return parameters;
    }

    protected override IssuesState CreateIssuesState() =>
        new(this, RepositoryInfoProviderType.Cli, state => state.RepositoryRootDirectory);

    public string[] RunTool(
        string executable,
        ProcessArgumentBuilder arguments,
        DirectoryPath directory,
        IDictionary<string, string>? variables = null)
    {
        var exitCode = this.StartProcess(
            executable,
            new ProcessSettings
            {
                Arguments = arguments,
                WorkingDirectory = directory,
                RedirectStandardOutput = true,
                EnvironmentVariables = variables,
            },
            out var output);

        return exitCode == 0 ? output.ToArray()
            : throw new InvalidOperationException($"{executable} exited with code {exitCode}:{System.Environment.NewLine}{string.Join(System.Environment.NewLine, output)}");
    }
}
