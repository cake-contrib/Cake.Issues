---
title: Build Servers
description: Documentation of the different build server implementations.
---

Build server addins let `Cake.Issues.BuildServer` report issues to a specific CI server's build run.
See [Build Server Integration] for how the core addin filters and posts issues.

<!-- markdownlint-disable-next-line MD033 -->
<div class="grid cards" markdown>

* :material-source-pull: **[AppVeyor]** – Integration with AppVeyor builds
* :material-source-pull: **[GitHub Actions]** – Integration with GitHub Actions

</div>

[AppVeyor]: appveyor/index.md
[GitHub Actions]: github-actions/index.md
[Build Server Integration]: ../how-cake-issues-works/build-server-integration.md

!!! tip
    See [How to implement support for build server] for instruction on how to implement support for
    additional build servers.

[How to implement support for build server]: ../extending/build-servers/overview.md
