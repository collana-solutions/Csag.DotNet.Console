---
"@collana-solutions/csag-dotnet-console": major
---

The package uses NLog 6. The `File` target no longer has some options, for example `concurrentWrites` and `enableArchiveFileCompression`. The `Mail`, `Network` and `WebService` targets moved to their own packages. Check your `NLog` section: with `throwConfigExceptions`, a removed option or a missing target makes the load fail, and the logger writes only to the console. See the [major changes of NLog 6](https://nlog-project.org/2025/04/29/nlog-6-0-major-changes.html).

| Package | From | To |
|---------|------|----|
| NLog | 5.3.4 | 6.2.2 |
| NLog.Extensions.Logging | 5.3.15 | 6.3.0 |
