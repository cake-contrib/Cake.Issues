---
title: Build Server Integration
description: How Cake Issues filters and reports issues to a build server.
---

The [Cake.Issues.BuildServer] core addin provides the `ReportIssuesToBuildServer` alias.
Pass it issues you have already collected, or pass one or more [issue providers] to read the
issues as part of the call. A [build server addin] determines how the issues are published.
Unlike [pull request integration], this pipeline reports issues to the current build rather
than managing pull request discussion threads.

<!-- markdownlint-disable MD046 -->
!!! note
    In most cases the integration will just work as expected.
    Using Cake Issues does not require an in-depth understanding of these concepts.
    For advanced scenarios, the pipeline below shows how to control which issues are posted.
<!-- markdownlint-restore -->

The reporting pipeline looks like this:

``` mermaid
graph LR
  filterIssues["`Filter
  issues`"]
  postIssues["`Post issues
  to the build`"]

  filterIssues --> postIssues;
```

* [Filter issues](#filter-issues)

    Applies issue limits and custom filters.

* [Post issues to the build](#post-issues-to-the-build)

    Publishes the remaining issues through the selected build server addin.

## Filter issues

Use [ReportIssuesToBuildServerSettings] when passing issues directly, or
[ReportIssuesToBuildServerFromIssueProviderSettings] when passing issue providers. Both use the
same filtering settings.

The overall filtering process looks like this:

``` mermaid
graph LR
  limitPerProvider["`Apply per-provider
  issue limit`"]
  limitTotal["`Apply global
  issue limit`"]
  customFilters["`Apply custom filters`"]

  limitPerProvider --> limitTotal;
  limitTotal --> customFilters;
```

* [Apply per-provider issue limit](#apply-per-provider-issue-limit)

    Limits how many issues each provider type can report.

* [Apply global issue limit](#apply-global-issue-limit)

    Limits how many issues are reported across all providers.

* [Apply custom filters](#apply-custom-filters)

    Runs any additional filters defined in the reporting settings.

When applying a limit, Cake Issues keeps higher-priority issues first. At the same priority,
issues related to a file come before issues without a file and are ordered by relative file path.

### Apply per-provider issue limit

`MaxIssuesToPostForEachIssueProvider` caps the number of issues for each provider type.
It defaults to `100`; set it to `null` to disable the limit. The core pipeline does not apply
overrides from `ProviderIssueLimits`.

### Apply global issue limit

`MaxIssuesToPost` caps the total number of issues left after the per-provider limit. It defaults
to `null`, which means there is no global limit.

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
server. Compare `ReportedIssues` with `PostedIssues` to see which issues were passed on for posting.

[Cake.Issues.BuildServer]: https://cakebuild.net/extensions/cake-issues-buildserver/
[issue providers]: ../issue-providers/index.md
[build server addin]: ../build-servers/index.md
[pull request integration]: pull-request-integration.md
[ReportIssuesToBuildServerSettings]: https://cakebuild.net/api/Cake.Issues.BuildServer/ReportIssuesToBuildServerSettings/
[ReportIssuesToBuildServerFromIssueProviderSettings]: https://cakebuild.net/api/Cake.Issues.BuildServer/ReportIssuesToBuildServerFromIssueProviderSettings/
[AppVeyor]: ../build-servers/appveyor/features.md
[GitHub Actions]: ../build-servers/github-actions/features.md
[BuildServerIssueResult]: https://cakebuild.net/api/Cake.Issues.BuildServer/BuildServerIssueResult/
