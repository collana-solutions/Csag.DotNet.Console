# @collana-solutions/csag-dotnet-console

## 7.0.1

### Patch Changes

- [#45](https://github.com/collana-solutions/Csag.DotNet.Console/pull/45) [`6b8a9e5`](https://github.com/collana-solutions/Csag.DotNet.Console/commit/6b8a9e53fe84a0aeb7c23627078209c3d6a8ec41) Thanks [@neoscie](https://github.com/neoscie)! - A run with a command line that is not valid exits with code 1. Examples are an unknown verb, an unknown option, and no arguments in an application without a default verb. Before, such a run wrote the message of the argument parser and exited with code 0, so a scheduler or a pipeline saw a successful run although no command ran. A request for the help screen or the version text (`--help`, `help`, `--version`, `version`) keeps the exit code 0. `RunAsync` sets `Environment.ExitCode`: a `Main` method that returns an exit code itself replaces that value.

## 7.0.0

### Major Changes

- [#41](https://github.com/collana-solutions/Csag.DotNet.Console/pull/41) [`c674ebb`](https://github.com/collana-solutions/Csag.DotNet.Console/commit/c674ebb12df1cded6f2c8a28dca57dd831754061) Thanks [@neoscie](https://github.com/neoscie)! - `check-deps` is a reserved word. If it appears in the arguments, it must be the only argument. Otherwise the run writes a message to stderr and exits with code 1, and no command runs. Before, `check-deps` together with other arguments went to the normal command handling. The argument parser no longer sees the word, so an application without a default verb no longer prints "Verb 'check-deps' is not recognized" during a check.

- [#41](https://github.com/collana-solutions/Csag.DotNet.Console/pull/41) [`c674ebb`](https://github.com/collana-solutions/Csag.DotNet.Console/commit/c674ebb12df1cded6f2c8a28dca57dd831754061) Thanks [@neoscie](https://github.com/neoscie)! - `check-deps` runs in the environment of the run: `DOTNET_ENVIRONMENT`, or `Production` if the variable is not set. Before, the host of the check always ran as `Development`, while the application code saw the real environment. The check now enables the registration validation itself (`ValidateOnBuild` and `ValidateScopes`), so it validates the registrations of the environment that the application really uses. The host of a normal run also gets the environment of the builder explicitly.

- [#41](https://github.com/collana-solutions/Csag.DotNet.Console/pull/41) [`c674ebb`](https://github.com/collana-solutions/Csag.DotNet.Console/commit/c674ebb12df1cded6f2c8a28dca57dd831754061) Thanks [@neoscie](https://github.com/neoscie)! - During `check-deps`, `Build()` validates the registrations, disposes the host, writes the result and ends the process. It does not return, so no application code after `Build()` runs during a check. A passed check writes one line to stdout and exits with code 0. A failed check writes one line for each broken registration to stderr, with no stack trace, and exits with code 1. Before, a passed check wrote nothing and a failed check ended with an unhandled exception. This version removes the public type `NoOperationConsole`.

- [#41](https://github.com/collana-solutions/Csag.DotNet.Console/pull/41) [`c674ebb`](https://github.com/collana-solutions/Csag.DotNet.Console/commit/c674ebb12df1cded6f2c8a28dca57dd831754061) Thanks [@neoscie](https://github.com/neoscie)! - `check-deps` applies no `ConfigureAppConfiguration` delegate and loads no NLog configuration. A secret provider that a delegate adds thus does not run in an image build, and a logging target without credentials cannot fail the check. The local configuration stays: `appsettings.json`, the file of the environment, environment variables and the command line. An exception from the application code still fails the check.

- [#40](https://github.com/collana-solutions/Csag.DotNet.Console/pull/40) [`08bc776`](https://github.com/collana-solutions/Csag.DotNet.Console/commit/08bc776971d7271cbfcea6aba9aa2b5b66b53704) Thanks [@dependabot](https://github.com/apps/dependabot)! - The package uses NLog 6. The `File` target no longer has some options, for example `concurrentWrites` and `enableArchiveFileCompression`. The `Mail`, `Network` and `WebService` targets moved to their own packages. Check your `NLog` section: with `throwConfigExceptions`, a removed option or a missing target makes the load fail, and the logger writes only to the console. See the [major changes of NLog 6](https://nlog-project.org/2025/04/29/nlog-6-0-major-changes.html).
  
  | Package | From | To |
  |---------|------|----|
  | NLog | 5.3.4 | 6.2.2 |
  | NLog.Extensions.Logging | 5.3.15 | 6.3.0 |

- [#41](https://github.com/collana-solutions/Csag.DotNet.Console/pull/41) [`c674ebb`](https://github.com/collana-solutions/Csag.DotNet.Console/commit/c674ebb12df1cded6f2c8a28dca57dd831754061) Thanks [@neoscie](https://github.com/neoscie)! - The package configures `DotNetConsoleLogger` itself, and this version removes `DotNetConsoleLogger.Initialize`: delete the call in `Program.cs`. `CreateDefaultBuilder` loads the `NLog` section of the local configuration, and `Build()` loads it again from the complete configuration, which includes the providers of `ConfigureAppConfiguration`. Without an `NLog` section, the logger writes to the console from the level `Info` on. If NLog cannot load a configuration, the logger does the same and reports the error there, and the application continues. `DotNetConsoleLogger.Log` does not throw: before `CreateDefaultBuilder` it writes to the console. Before, an exception from `CreateDefaultBuilder` got lost, because the `catch` block of `Program.cs` read the logger before `Initialize`. During `check-deps`, the logger loads no NLog configuration and writes to stderr, so stdout holds only the result of the check.

- [#41](https://github.com/collana-solutions/Csag.DotNet.Console/pull/41) [`c674ebb`](https://github.com/collana-solutions/Csag.DotNet.Console/commit/c674ebb12df1cded6f2c8a28dca57dd831754061) Thanks [@neoscie](https://github.com/neoscie)! - The package targets `net8.0` and `net10.0`. Each target uses the Microsoft.Extensions packages of its own .NET release: 8.0 for `net8.0`, 10.0 for `net10.0`. An application on .NET 10 thus needs no explicit references to lift these packages to supported versions. The `net6.0` target is gone, because .NET 6 is out of support.

## 6.0.0

### Major Changes

- [#27](https://github.com/collana-solutions/Csag.DotNet.Console/pull/27) [`6be6297`](https://github.com/collana-solutions/Csag.DotNet.Console/commit/6be629730224468c0d597dcd9b265206aa147528) Thanks [@neotrow](https://github.com/neotrow)! - The package moves to a new ID and new namespaces. Apart from that, 6.0.0 brings the changes listed in the other entries of this release, which were not part of 5.0.1.
  
  **New package ID:**
  
  | Up to 5.0.1 | From 6.0.0 |
  | --- | --- |
  | `Neolution.DotNet.Console` | `Csag.DotNet.Console` |
  
  **To migrate:**
  
  1. Replace the `Neolution.DotNet.Console` package reference with `Csag.DotNet.Console`, at 6.0.0 or later.
  2. Change the namespaces: `using Neolution.DotNet.Console;` becomes `using Csag.DotNet.Console;`, and the same for `.Abstractions`, `.Attributes` and `.Logging`.
  3. In the NLog configuration, load the extensions from the new assembly name. The assembly is now `Csag.DotNet.Console`, so NLog cannot load `Neolution.DotNet.Console` any more: with `throwConfigExceptions` the logger setup fails, and without it `${NLNHelperLogLevel}` renders nothing.
  
     ```json
     "NLog": {
       "extensions": [
         { "assembly": "Csag.DotNet.Console" }
       ]
     }
     ```
  
  These names stay as they are, so the rest of an existing configuration keeps working: the `${NLNHelperLogLevel}` layout renderer, the `NLog` configuration section, the `DOTNET_` prefix for environment variables, the `check-deps` verb and the type names such as `DotNetConsole`, `DotNetConsoleLogger` and `IDotNetConsoleCommand<TOptions>`.
  
  The `Neolution.DotNet.Console` ID gets deprecated on nuget.org, with `Csag.DotNet.Console` as the alternate. Its existing versions stay available, but it gets no new releases.

- [#25](https://github.com/collana-solutions/Csag.DotNet.Console/pull/25) [`a2a6317`](https://github.com/collana-solutions/Csag.DotNet.Console/commit/a2a6317e10f66989bb61d866a932bef00a5bf1d2) Thanks [@neoscie](https://github.com/neoscie)! - `DotNetConsoleException` no longer has the `[Serializable]` attribute and the protected serialization constructor. Formatter-based serialization is obsolete in .NET (`SYSLIB0051`). Only a subclass that calls that constructor, or code that serializes the exception with `BinaryFormatter`, has to change.

### Minor Changes

- [#25](https://github.com/collana-solutions/Csag.DotNet.Console/pull/25) [`a2a6317`](https://github.com/collana-solutions/Csag.DotNet.Console/commit/a2a6317e10f66989bb61d866a932bef00a5bf1d2) Thanks [@neoscie](https://github.com/neoscie)! - New static class `DotNetConsoleLogger` for the application's own logger. `Initialize(IConfiguration)` loads NLog from the `NLog` configuration section and falls back to a plain console logger if that fails, `Log` returns the logger, and `Shutdown()` flushes it before the application exits. The README shows it in `Program.cs`. `DotNetConsole` writes its "Operation was canceled by the user." message through this logger, so the message only appears after `Initialize` has been called.

### Patch Changes

- [#25](https://github.com/collana-solutions/Csag.DotNet.Console/pull/25) [`a2a6317`](https://github.com/collana-solutions/Csag.DotNet.Console/commit/a2a6317e10f66989bb61d866a932bef00a5bf1d2) Thanks [@neoscie](https://github.com/neoscie)! - Scrutor 6.1.0 (5.0.1 used 6.0.1). The minimum versions of the other dependencies stay as in 5.0.1.

## [5.0.1] - 2026-03-25

### Added

- `ConfigureAppConfiguration` method to `DotNetConsoleBuilder` (re-)enabling custom configuration providers
- `CustomArgumentParsingAttribute` to allow verbs to accept unknown arguments for manual parsing

### Fixed

- Fixed configuration provider timing: `DotNetConsole.Configuration` now properly reflects all configuration providers (including those added via `ConfigureAppConfiguration`) when accessed early in the application lifecycle.

## [5.0.0] - 2025-01-27

### Added

- Added cancellation token support for commands
- Added a built-in `check-deps` command that validates the application's Dependency Injection setup by ensuring all required services are fully and correctly registered in the composition root.

### Changed

- Updated Scrutor to v6.0.1
- Updated NLog.Extensions.Logging to v5.3.15
- Updated Microsoft.Extensions.Configuration.Json to v8.0.1
- Updated Microsoft.Extensions.Configuration.UserSecrets to v8.0.1
- Updated Microsoft.Extensions.DependencyInjection to v8.0.1
- Updated Microsoft.Extensions.Hosting to v8.0.1
- Updated Microsoft.Extensions.Logging to v8.0.1
- Updated Microsoft.Extensions.Logging.Configuration to v8.0.1

## [3.0.4] - 2024-11-28

### Fixed

- Resolved another case where appsettings.json was being loaded from the current working directory instead of the executable's directory.

## [3.0.3] - 2024-10-09

### Fixed

- Resolved an issue where appsettings.json was being loaded from the current working directory instead of the executable's directory.

## [3.0.2] - 2024-10-04

### Fixed

- If a default verb is defined, calls of the application that only use parameters should be allowed

### Changed

- Updated NLog.Extensions.Logging to v5.3.14

## [3.0.1] - 2024-10-02

### Fixed

- Bump version number to 3.0.1 to release the package to nuget.org

## [3.0.0] - 2024-09-30

### Changed

- Updated everything to .NET 8
- Enabled nullable reference types
- Changed app builder initialization code to resemble the current default ASP.NET Core hosting model
- If a default verb is defined, the verb passed by the user must strictly match one of the available verbs
- Updated NLog to v5.3.4
- Updated NLog.Extensions.Logging to v5.3.13

### Added

- Commands are now async by default, they must use the new `IDotNetConsoleCommand` interface instead of `IConsoleAppCommand` and `IAsyncConsoleAppCommand`.

### Removed

- Lots of classes that were originally copied from the ASP.NET Core hosting model source code and are now no longer needed
- Removed `IAsyncConsoleAppCommand` and `IConsoleAppCommand` in favor of the new `IDotNetConsoleCommand` interface

## [2.0.2] - 2024-06-06

### Fixed

- Added README.md file to the NuGet package

## [2.0.1] - 2024-06-06

### Changed

- Updated NLog to v5.3
- Updated Neolution.CodeAnalysis to v3.0.5

## [2.0.0] - 2024-02-07

### Fixed

- Create Console App Scope asynchronously
- Cleaned repository from now unused Azure DevOps files

### Added

- Async Console Application variant
- MIT licence expression for NuGet package

### Changed

- Updated NLog to V5
- Updated CommandLineParser to v2.9.1

### Removed

- Removed AWS NLog Logger assembly that was used for logging to Amazon CloudWatch

[3.0.1]: https://github.com/neolution-ch/Neolution.DotNet.Console/compare/v3.0.0...v3.0.1
[3.0.0]: https://github.com/neolution-ch/Neolution.DotNet.Console/compare/v2.0.2...v3.0.0
[2.0.2]: https://github.com/neolution-ch/Neolution.DotNet.Console/compare/v2.0.1...v2.0.2
[2.0.1]: https://github.com/neolution-ch/Neolution.DotNet.Console/compare/v2.0.0...v2.0.1
[2.0.0]: https://github.com/neolution-ch/Neolution.DotNet.Console/compare/v1.1.0-beta1...v2.0.0
[3.0.4]: https://github.com/neolution-ch/Neolution.DotNet.Console/compare/v3.0.3...v3.0.4
[3.0.3]: https://github.com/neolution-ch/Neolution.DotNet.Console/compare/v3.0.2...v3.0.3
[3.0.2]: https://github.com/neolution-ch/Neolution.DotNet.Console/compare/v3.0.2-rc.0...v3.0.2
[5.0.0]: https://github.com/neolution-ch/Neolution.DotNet.Console/compare/v4.0.0...v5.0.0
[4.0.0]: https://github.com/neolution-ch/Neolution.DotNet.Console/compare/v4.0.0-rc.0...v4.0.0
[5.0.1]: https://github.com/neolution-ch/Neolution.DotNet.Console/compare/v5.0.1-beta.2...v5.0.1
