---
"@collana-solutions/csag-dotnet-console": major
---

The package sets up `DotNetConsoleLogger` itself, and `DotNetConsoleLogger.Initialize` is removed: delete the call in `Program.cs`. `CreateDefaultBuilder` loads the `NLog` section of the local configuration, and `Build()` loads it again from the complete configuration, which includes the providers of `ConfigureAppConfiguration`. If a configuration cannot be loaded, the logger writes to the console and reports the error there, and the application continues. `DotNetConsoleLogger.Log` no longer throws: before `CreateDefaultBuilder` it writes to the console. Before, an exception from `CreateDefaultBuilder` got lost, because the `catch` block of `Program.cs` read the logger before `Initialize`. During `check-deps`, the logger writes to the console and loads no NLog configuration.
