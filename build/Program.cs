using Cake.Frosting;

var host = new CakeHost()
    .UseContext<BuildContext>()
    .AddAssembly(typeof(IssuesTask).Assembly);

if (Environment.GetEnvironmentVariable("GITHUB_REPOSITORY")?.Equals(
        "cake-contrib/Cake.Issues", StringComparison.OrdinalIgnoreCase) == true &&
    !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("CODECOV_REPO_TOKEN")))
{
    host.InstallTool(new Uri("nuget:?package=CodecovUploader&version=0.8.0"));
}

return host.Run(args);
