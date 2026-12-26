using Cake.Common.Diagnostics;
using Cake.Common.IO;
using Cake.Frosting;
using NuGet.Packaging;
using NuGet.Versioning;

[TaskName("Create-NuGet-Packages")]
[IsDependentOn(typeof(CompileTask))]
public sealed class CreatePackagesTask : FrostingTask<BuildContext>
{
    public override void Run(BuildContext context)
    {
        if (!context.BuildConfiguration.Equals("Release", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("The NuGet specifications package Release build outputs.");
        }

        // The nuspec file paths are relative to each specification, including on Linux.
        var directory = context.State.RepositoryRootDirectory.Combine("nuspec").Combine("nuget");
        var version = NuGetVersion.Parse(context.Version.PackageVersion);
        context.EnsureDirectoryExists(context.Packages);
        foreach (var spec in context.GetFiles($"{directory}/*.nuspec").OrderBy(path => path.FullPath))
        {
            var package = new PackageBuilder(spec.FullPath, spec.GetDirectory().FullPath, token =>
                throw new InvalidOperationException($"Unexpected NuGet specification token: {token}"), false)
            {
                Version = version,
            };
            var output = context.Packages.CombineWithFilePath($"{package.Id}.{version.ToNormalizedString()}.nupkg");
            context.Information("Creating {0}", output.GetFilename());
            using var stream = File.Create(output.FullPath);
            package.Save(stream);
        }
    }
}

[TaskName("Package")]
[IsDependentOn(typeof(TestTask))]
[IsDependentOn(typeof(CreatePackagesTask))]
public sealed class PackageTask : FrostingTask<BuildContext>;
