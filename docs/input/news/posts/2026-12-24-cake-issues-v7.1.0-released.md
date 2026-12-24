---
title: Cake Issues v7.1.0 Released
date: 2026-12-24
categories:
  - Release Notes
links:
  - documentation/issue-providers/sarif/index.md
  - documentation/issue-providers/msbuild/index.md
  - documentation/issue-providers/tap/index.md
  - documentation/report-formats/sarif/index.md
---

Cake Issues version 7.1.0 has been released.
This release fixes SARIF reporting for empty issue sets and updates dependencies in the MSBuild,
SARIF and TAP addins.

<!-- more -->

This post shows the highlights included in this release.
For update instructions skip to [Updating from previous versions](#updating-from-previous-versions).

❤ Huge thanks to our community! This release would not have been possible without your support and
contributions! ❤

People working on this release:

* [pascalberger](https://github.com/pascalberger)

People reporting issues:

* [christianbumann](https://github.com/christianbumann)

## SARIF bug fix

`Cake.Issues.Reporting.Sarif` now writes an empty `runs` array instead of `runs: null` when a
report contains no issues.

## Dependency updates

The following dependency updates are included:

* `Cake.Issues.MsBuild` now uses MSBuild.StructuredLogger 2.3.285.
* `Cake.Issues.Reporting.Sarif` and `Cake.Issues.Sarif` now use Sarif.Sdk 5.10.0.
* `Cake.Issues.Tap` now uses YamlDotNet 18.1.1.

## Updating from previous versions

Cake.Issues 7.1.0 addins are compatible with any 7.x addins.
To update to the new version bump the version of the specific addins.

For details see [release notes](https://github.com/cake-contrib/Cake.Issues/releases/tag/7.1.0)
