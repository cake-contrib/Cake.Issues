---
title: Build Server Integration
description: How Cake Issues filters and reports issues to a build server.
---

The [Cake.Issues.BuildServer] core addin provides the `ReportIssuesToBuildServer` alias.
Pass it issues you have already collected, or pass one or more [issue providers] to read the
issues as part of the call. A [build server addin] determines how the issues are published.
Unlike [pull request integration], this pipeline reports issues to the current build rather
than managing pull request discussion threads.

The reporting pipeline looks like this:

``` mermaid
graph LR
  initialize["Initialize build server"]
  limitPerProvider["Apply per-provider limit"]
  limitTotal["Apply global limit"]
  customFilters["Apply custom filters"]
  post["Post issues to the build"]

  initialize --> limitPerProvider --> limitTotal --> customFilters --> post
```

## Initialize the build server

The selected build server addin is initialized with the reporting settings before any issues
are filtered or posted. If initialization returns `false`, Cake Issues logs a warning and
returns the reported issues without posting any of them.

## Filter issues

Use [ReportIssuesToBuildServerSettings] when passing issues directly, or
[ReportIssuesToBuildServerFromIssueProviderSettings] when passing issue providers. Both use the
same filtering settings.

### Limit the number of issues

| Setting | Scope | Default |
| --- | --- | --- |
| `MaxIssuesToPostForEachIssueProvider` | Maximum number of issues for each provider type. | `100` |
| `MaxIssuesToPost` | Maximum number of issues across all providers in this call. | `null` (no limit) |

Set either limit to `null` to disable it. The pipeline applies the per-provider limit first,
then applies the global limit to the remaining issues. The core pipeline does not apply overrides
from `ProviderIssueLimits`.

When applying a limit, Cake Issues keeps higher-priority issues first. At the same priority,
issues related to a file come before issues without a file and are ordered by relative file path.

For example, with 120 MSBuild issues and 60 SARIF issues, the default per-provider limit keeps
100 MSBuild issues and all 60 SARIF issues. Setting `MaxIssuesToPost` to `75` then keeps the
top 75 of those 160 issues regardless of provider.

### Apply custom filters

Add functions to `IssueFilters` to further narrow the list, for example by excluding issues
from a specific rule. Cake Issues applies the filters in the order they were added, after both
count limits. Issues removed by a custom filter are not replaced with issues discarded by a limit,
so the number posted can be below the configured maximum.

## Post issues to the build

The selected build server addin publishes the remaining issues as native build output:
[AppVeyor] writes build messages, while [GitHub Actions] creates annotations.
GitHub Actions annotations can also appear on a pull request, but they are not discussion threads.

The alias returns a [BuildServerIssueResult] with two collections:

* `ReportedIssues`: All issues supplied to the reporting pipeline, before filtering.
* `PostedIssues`: The issues passed to the build server for posting.

## Troubleshooting

Run Cake with `--verbosity=diagnostic` to see the configured limits and the number of custom
filters. The log also shows how many issues were filtered and how many were passed to the build
server. If nothing was posted, look for an initialization warning and compare `ReportedIssues`
with `PostedIssues`.

[Cake.Issues.BuildServer]: https://cakebuild.net/extensions/cake-issues-buildserver/
[issue providers]: ../issue-providers/index.md
[build server addin]: ../build-servers/index.md
[pull request integration]: pull-request-integration.md
[ReportIssuesToBuildServerSettings]: https://cakebuild.net/api/Cake.Issues.BuildServer/ReportIssuesToBuildServerSettings/
[ReportIssuesToBuildServerFromIssueProviderSettings]: https://cakebuild.net/api/Cake.Issues.BuildServer/ReportIssuesToBuildServerFromIssueProviderSettings/
[AppVeyor]: ../build-servers/appveyor/features.md
[GitHub Actions]: ../build-servers/github-actions/features.md
[BuildServerIssueResult]: https://cakebuild.net/api/Cake.Issues.BuildServer/BuildServerIssueResult/
