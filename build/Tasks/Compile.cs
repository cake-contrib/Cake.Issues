using Cake.Common.IO;
using Cake.Common.Tools.DotNet;
using Cake.Common.Tools.DotNet.Build;
using Cake.Common.Tools.DotNet.MSBuild;
using Cake.Common.Tools.DotNet.Restore;
using Cake.Core;
using Cake.Core.IO;
using Cake.Frosting;

[TaskName("DotNet-Restore")]
public sealed class RestoreTask : FrostingTask<BuildContext>
{
    public override void Run(BuildContext context) =>
        context.DotNetRestore(context.Solution, new DotNetRestoreSettings
        {
            LockedMode = !context.IsLocal,
            WorkingDirectory = context.Source,
        });
}

[TaskName("DotNet-Build")]
[IsDependentOn(typeof(CleanTask))]
[IsDependentOn(typeof(VersionTask))]
[IsDependentOn(typeof(RestoreTask))]
[IsDependeeOf(typeof(ReadIssuesTask))]
public sealed class CompileTask : FrostingTask<BuildContext>
{
    public override void Run(BuildContext context)
    {
        var log = context.Parameters.OutputDirectory.CombineWithFilePath("build.binlog");
        var version = context.Version;
        var msbuild = new DotNetMSBuildSettings()
            .WithProperty("Version", version.PackageVersion)
            // Addins reference one another and support all releases of the same major version.
            .WithProperty("AssemblyVersion", $"{version.MajorMinorPatch.Split('.')[0]}.0.0.0")
            .WithProperty("FileVersion", version.MajorMinorPatch)
            .WithProperty("InformationalVersion", version.InformationalVersion.ToLowerInvariant())
            .WithProperty("TreatWarningsAsErrors", "true");
        if (!context.IsLocal)
        {
            msbuild.WithProperty("ContinuousIntegrationBuild", "true");
        }

        context.DotNetBuild(context.Solution, new DotNetBuildSettings
        {
            Configuration = context.BuildConfiguration,
            NoRestore = true,
            WorkingDirectory = context.Source,
            MSBuildSettings = msbuild,
            ArgumentCustomization = args => args.AppendSwitchQuoted("-bl", ":", log.FullPath),
        });

        context.Parameters.InputFiles.AddMsBuildBinaryLogFilePath(log);
    }
}
