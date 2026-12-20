---
title: How to build addins
description: Instructions how to build individual Cake Issues addins.
---

Ensure the following prerequisites are fulfilled:

* .NET 10 and .NET 11 SDKs installed (see `src/global.json` for the build SDK)

The build scripts run the [Cake Frosting] project in `build/`:

<!-- markdownlint-disable MD046 -->
=== ":material-microsoft-windows: Windows"

    ```powershell
    .\build.ps1
    ```

=== ":material-apple: macOS"

    ```bash
    ./build.sh
    ```

=== ":material-linux: Linux"

    ```bash
    ./build.sh
    ```
<!-- markdownlint-restore -->

To run only part of the build a task can be passed using the `--target=<TASK>` syntax:

| Task                    | Description                                                                                                                          |
|-------------------------|--------------------------------------------------------------------------------------------------------------------------------------|
| `DotNet-Build`          | Builds all addins                                                                                                                    |
| `Create-NuGet-Packages` | Builds and creates NuGet packages for all addins. The NuGet packages are available in the `BuildArtifacts\Packages\NuGet` directory. |
| `Test`                  | Builds all addins and runs unit tests. Coverage report is available in the `BuildArtifacts\TestCoverage` directory.                  |

Without a target, the build also checks the MSBuild binary log with Cake Issues.
The `CI` target adds publishing tasks that only run on the appropriate CI build.

[Cake Frosting]: https://cakebuild.net/docs/running-builds/runners/cake-frosting
