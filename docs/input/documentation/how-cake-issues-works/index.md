---
title: How Cake Issues Works
description: Overview about the architecture of Cake Issues.
---

The Cake Issues addins use a modular architecture that can be extended to support additional
analyzers, linters, report formats, build servers, and pull request systems.

![](./assets/overview.drawio)

## Read and create issues

The `Cake.Issues` addin provides aliases for creating issues or reading issues using one or more
issue providers.

Support for different code analyzers and linters is provided through [issue provider] addins
which cover a wide range of [linters and tools].

The issues are read into [IIssue](https://cakebuild.net/api/Cake.Issues/IIssue/) objects
which then can be passed to [Cake.Issues.Reporting addin](#create-issue-reports),
reported to [pull requests or build servers](#write-issues-to-pull-requests-and-build-servers),
or further processed in the build script.

The use of [issue provider] addins, which contain the parsing logic for individual tool output formats,
and the use of [IIssue](https://cakebuild.net/api/Cake.Issues/IIssue/) as common data structure,
allows to abstract the tooling output from other concerns like integration with
build systems, pull request workflow or the creation of reports.

## Create issue reports

The `Cake.Issues.Reporting` addin provides aliases for creating reports for issues
which are read or have been created using the [Cake.Issues addin](#read-and-create-issues).

Support for different report formats is provided through [report format] addins.

## Write issues to pull requests and build servers

The `Cake.Issues.PullRequests` core addin reports issues as pull request comments through
[pull request system] addins. See [Pull Request Integration] for details.

The `Cake.Issues.BuildServer` core addin reports issues to the current build through
[build server] addins. See [Build Server Integration] for details.

[issue provider]: ../issue-providers/index.md
[linters and tools]: ../supported-tools.md
[report format]: ../report-formats/index.md
[pull request system]: ../pull-request-systems/index.md
[build server]: ../build-servers/index.md
[Pull Request Integration]: pull-request-integration.md
[Build Server Integration]: build-server-integration.md
