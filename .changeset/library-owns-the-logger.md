---
"@collana-solutions/csag-dotnet-console": major
---

The package configures `DotNetConsoleLogger` itself, and this version removes `DotNetConsoleLogger.Initialize`: delete the call in `Program.cs`. `CreateDefaultBuilder` loads the `NLog` section of the local configuration, and `Build()` loads it again from the complete configuration, which includes the providers of `ConfigureAppConfiguration`. Without an `NLog` section, the logger writes to the console from the level `Info` on. If NLog cannot load a configuration, the logger does the same and reports the error there, and the application continues. `DotNetConsoleLogger.Log` does not throw: before `CreateDefaultBuilder` it writes to the console. Before, an exception from `CreateDefaultBuilder` got lost, because the `catch` block of `Program.cs` read the logger before `Initialize`. During `check-deps`, the logger loads no NLog configuration and writes to stderr, so stdout holds only the result of the check.
