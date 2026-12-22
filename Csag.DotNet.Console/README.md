# Csag.DotNet.Console

[![NuGet](https://img.shields.io/nuget/v/Csag.DotNet.Console.svg)](https://www.nuget.org/packages/Csag.DotNet.Console)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](https://github.com/collana-solutions/Csag.DotNet.Console/blob/main/LICENSE)

Csag.DotNet.Console is a library for building .NET console applications. It uses the Microsoft.Extensions.Hosting model to provide a familiar setup for dependency injection, logging, and command-line parsing.

This project works for simple CLI tools as well as longer-running console services, and supports cancellation tokens, configuration from JSON, environment variables, or command-line arguments.

> Up to version 5.0.1 this package was published as `Neolution.DotNet.Console`. To switch, follow [Migrate from Neolution.DotNet.Console to Csag.DotNet.Console](#migrate-from-neolutiondotnetconsole-to-csagdotnetconsole).

## Features

- Async commands with cancellation support
- Dependency injection setup matching ASP.NET Core patterns
- Command-line parsing with verb and option support
- Logging integration using NLog
- Configuration from appsettings.json, environment variables, user secrets, and command line
- Strict verb matching to prevent unintended command execution
- A built-in `check-deps` command to validate the service registrations
- Support for multiple environments (Development, Production, etc.)
- Automatic scope creation for each command execution to support scoped services

## Installation

Install the package via NuGet:

### .NET CLI

```sh
dotnet add package Csag.DotNet.Console
```

### Package Manager

```powershell
Install-Package Csag.DotNet.Console
```

## Getting Started

To help you kickstart your console application, we've provided a [demo application](https://github.com/collana-solutions/Csag.DotNet.Console/blob/main/Csag.DotNet.Console.Demo/Program.cs) that demonstrates the basic usage of this package.

### Example Main Method with Startup Class (Recommended)

Below is the recommended pattern for your `Program.cs` entry point, using a `Startup` class for service registration and configuration:

```csharp
// Program.cs
namespace Csag.DotNet.Console.Demo
{
    public static class Program
    {
        public static async Task Main(string[] args)
        {
            try
            {
                var builder = DotNetConsole.CreateDefaultBuilder(args);

                var startup = new Startup(builder.Environment, builder.Configuration);
                startup.ConfigureServices(builder.Services);

                var console = builder.Build();
                await console.RunAsync();
            }
            catch (Exception ex)
            {
                DotNetConsoleLogger.Log.Error(ex, "Stopped program because of an unexpected exception");
                throw;
            }
            finally
            {
                // Ensure to flush and stop internal timers/threads before application-exit (Avoid segmentation fault on Linux)
                DotNetConsoleLogger.Shutdown();
            }
        }
    }
}
```

The package configures the logger, so `Program.cs` needs no setup line. `DotNetConsoleLogger.Log` works everywhere in `Main`:

- `CreateDefaultBuilder` loads the `NLog` section from the local configuration.
- `Build()` loads it again, with the providers of `ConfigureAppConfiguration`.
- Without an `NLog` section, the logger writes to the console, from the level `Info` on.
- If NLog cannot load the section, the logger does the same and shows the error.
- During a dependency check, the logger loads no NLog configuration and writes to stderr.

```csharp
// Startup.cs
namespace Csag.DotNet.Console.Demo
{
    using Microsoft.Extensions.Configuration;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Hosting;

    /// <summary>
    /// The startup class, composition root for the application.
    /// </summary>
    internal class Startup
    {
        public Startup(IHostEnvironment environment, IConfiguration configuration)
        {
            this.Environment = environment;
            this.Configuration = configuration;
        }

        public IHostEnvironment Environment { get; }
        public IConfiguration Configuration { get; }

        public void ConfigureServices(IServiceCollection services)
        {
            // Register your services here. This is the main place for service registrations.
            // Example: services.AddHttpClient();

            // You have full access to IHostEnvironment and IConfiguration here.
            // Use 'this.Environment' to register services based on the environment (e.g., Development, Production).
            // Use 'this.Configuration' to register/configure services based on configuration values.
        }
    }
}
```

This pattern keeps your `Program.cs` clean and delegates service registration and configuration to a dedicated `Startup` class, similar to ASP.NET Core applications.

## Usage

### Defining a Command

To add a command, implement the `IDotNetConsoleCommand<TOptions>` interface. For example:

```csharp
using CommandLine;
using Csag.DotNet.Console.Abstractions;

[Verb("echo", HelpText = "Write a string into the console.")]
public class EchoOptions
{
    [Value(0)]
    public string? Message { get; set; }
}

public class EchoCommand : IDotNetConsoleCommand<EchoOptions>
{
    public async Task RunAsync(EchoOptions options, CancellationToken cancellationToken)
    {
        Console.WriteLine($"Echo: {options.Message}");
        await Task.CompletedTask;
    }
}
```

The library will automatically discover and register all commands (classes implementing `IDotNetConsoleCommand<TOptions>`).

### Running the Application

Run your application and specify the command verb as an argument. The library uses [CommandLineParser](https://github.com/commandlineparser/commandline) verbs and options internally, so you can invoke your command like this:

```sh
dotnet run -- [verb] [options]
```

Replace `[verb]` with the name of your command (e.g., `echo`). Any additional options or parameters defined in your command will be parsed and passed automatically.

## Dependency Validation with check-deps

`check-deps` validates the service registrations and runs no command. ASP.NET Core does this validation (`ValidateOnBuild` and `ValidateScopes`) in `Development` only. The check does it in each environment.

### Coverage

The check examines the constructors of the services that you register by type. It creates no instance.

Found:

- A constructor parameter without a registration, also with `[FromKeyedServices]`
- A circular dependency between constructors
- A singleton that uses a scoped service
- A service without exactly one usable constructor

Not found:

- Errors behind a factory registration
- Errors in an open generic registration that no closed service uses
- Services from `IServiceProvider` or `ActivatorUtilities`
- A constructor that throws
- Options that are not valid

### Usage

```sh
# From the project directory
dotnet run -- check-deps

# On the built or published application
dotnet MyApp.dll check-deps
```

`dotnet run` applies `launchSettings.json`, which can set the environment. In an image build, run the check in the final stage of the Dockerfile, on the published files:

```dockerfile
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

# Fail the image build if a registration is not valid
RUN dotnet MyApp.dll check-deps

ENTRYPOINT ["dotnet", "MyApp.dll"]
```

### Environment

The check uses `DOTNET_ENVIRONMENT`, or `Production` if the variable is not set. It does not change the environment.

### Skipped startup code

The code before `Build()` runs, because it adds the registrations. The check skips:

- The delegates of `ConfigureAppConfiguration`, for example a secret provider
- The NLog configuration

The local configuration stays: `appsettings.json`, the file of the environment, environment variables and the command line. If your composition root needs a value, put a value that is not secret in `appsettings.json`. An exception in your composition root fails the check.

### Output and exit codes

The check ends the process in `Build()`. Code after `Build()` does not run.

- Valid: the check writes one line to stdout, exit code 0.
- Not valid: the check writes one line for each error to stderr, exit code 1.

Your startup code can write more lines. The lines of the check start with `check-deps:`.

```text
check-deps: Error while validating the service descriptor 'ServiceType: MyApp.IReportService Lifetime: Transient ImplementationType: MyApp.ReportService': Unable to resolve service for type 'MyApp.IClock' while attempting to activate 'MyApp.ReportService'.
```

### Arguments

`check-deps` must be the only argument. Otherwise the run fails with exit code 1 and starts no command.

## Migration Guides

### Migrate to 7.0

- **Target frameworks.** The package does not support `net6.0` any more.
- **Package versions.** If your project references a `Microsoft.Extensions.*` package directly, remove that reference or use a later version. If the direct version is too old, the restore fails with `NU1605`.
- **NLog 6.** The `File` target no longer has some options, for example `concurrentWrites` and `enableArchiveFileCompression`. The `Mail`, `Network` and `WebService` targets moved to their own packages. Check your `NLog` section: with `throwConfigExceptions`, a removed option or a missing target makes the load fail, and the logger writes only to the console. See the [major changes of NLog 6](https://nlog-project.org/2025/04/29/nlog-6-0-major-changes.html).
- **Logger.** Delete the call of `DotNetConsoleLogger.Initialize` and your own NLog setup, for example `LogManager.Setup().LoadConfigurationFromSection(...)`. Log with `DotNetConsoleLogger.Log` and end with `DotNetConsoleLogger.Shutdown()`. The package loads the `NLog` section, and `Build()` replaces a configuration that your code sets before it. Without an `NLog` section, the application now logs to the console from the level `Info` on. Before, it logged nothing.
- **Environment.** The check uses the environment of the run, not `Development`.
- **Skipped startup code.** The check skips the delegates of `ConfigureAppConfiguration` and NLog. If your composition root needs a value from such a provider, put a value that is not secret in `appsettings.json`.
- **`Build()`.** During a check, `Build()` ends the process. Version 7.0 removes `NoOperationConsole`.
- **Arguments.** `check-deps` must be the only argument. Set the environment with `DOTNET_ENVIRONMENT`.

You can delete these workarounds:

- A copy of the `check-deps` test in `Program.cs`
- A step that moves or edits `appsettings.json` before the check
- `DOTNET_ENVIRONMENT` as a guard against secret providers
- `dotnet run ... -- check-deps` in the build stage: run the check in the final stage

From `Neolution.DotNet.Console`, first do [Migrate from Neolution.DotNet.Console to Csag.DotNet.Console](#migrate-from-neolutiondotnetconsole-to-csagdotnetconsole).

### Migrate from Neolution.DotNet.Console to Csag.DotNet.Console

From 6.0.0 on, the package is published as `Csag.DotNet.Console`, and its namespaces start with `Csag.DotNet.Console`. The `Neolution.DotNet.Console` package gets no new releases.

1. Replace the `Neolution.DotNet.Console` package reference with `Csag.DotNet.Console`, at 6.0.0 or later.
2. Change the namespaces: `using Neolution.DotNet.Console;` becomes `using Csag.DotNet.Console;`, and the same for `.Abstractions`, `.Attributes` and `.Logging`.
3. In the NLog configuration, load the extensions from the new assembly name. NLog cannot load `Neolution.DotNet.Console` any more: with `throwConfigExceptions` the logger setup fails, and without it `${NLNHelperLogLevel}` renders nothing.

   ```json
   "NLog": {
     "extensions": [
       { "assembly": "Csag.DotNet.Console" }
     ]
   }
   ```

Everything else in an existing configuration keeps working, because these names stay the same: the `${NLNHelperLogLevel}` layout renderer, the `NLog` configuration section, the `DOTNET_` prefix for environment variables, the `check-deps` verb and the type names such as `DotNetConsole`, `DotNetConsoleLogger` and `IDotNetConsoleCommand<TOptions>`.

### Migrate from V3 to V5

> ⚠️ *Note: V4 was intentionally skipped, there is no V4 release.*

To support cancellation tokens, the `IDotNetConsoleCommand` interface had to be changed: The `RunAsync` method now requires also a `CancellationToken` as a parameter. This change is breaking, so you will need to update your commands to reflect this change.

#### ConfigureAppConfiguration

The [`ConfigureAppConfiguration`](https://github.com/collana-solutions/Csag.DotNet.Console/blob/main/Csag.DotNet.Console/DotNetConsoleBuilder.cs#L87) method is now part of the `DotNetConsoleBuilder` and can be called after the builder has been instantiated.

```csharp
var builder = DotNetConsole.CreateDefaultBuilder(args);
builder.ConfigureAppConfiguration((context, config) =>
{
    config.AddGoogleSecrets(options => { /* configuration */ });
});
```

### Migrate from V2 to V3

In .NET 6 the hosting model for ASP.NET Core applications was changed, we adjusted to that to fulfill the primary goal of this package: to provide a seamless and intuitive user experience. This introduces breaking changes that are explained below.

#### Removed `ICompositionRoot` interface and `UseCompositionRoot` extension method

The builder returned from calling `DotNetConsole.CreateDefaultBuilder(args)` now has a `Services` property that can be used to register services. Like in ASP.NET, this can now be done directly in `Program.cs`.

Refer to the example above for the preferred structure of your Main method.

#### Async by default

All commands are now async by default. Use the new `IDotNetConsoleCommand` interface instead of `IConsoleAppCommand` and `IAsyncConsoleAppCommand`.

#### Service registration validation

The service registrations are now validated when `app.Build()` is called. This means that the application will not start if not all services that are registered (even if not used during runtime) can be created by the DI container or when there are scope/lifetime issues with the services.

#### Strict verb matching when default verb is defined

If one verb is defined as default, but the verb passed as argument is not matching any of the available verbs, the builder will no longer build a console application and instead throw an exception. This is done to avoid running the default verb command if the user accidentally uses a verb that is not available or simply made a typo.

E.g. if the app uses `start` as the default verb and the user intention is to start the command assigned to the verb `echo` but mistypes it as `eccho` or similar, the builder will fail with an exception. Previous versions would have run the `start` command, because it's defined as default verb, but it was not the intention.

### Migrate from V1 to V2

V2 **introduces breaking changes** from V1, primarily because it upgrades NLog to Version 5. For a detailed review of these changes, please refer to the [official NLog release notes](https://nlog-project.org/2021/08/25/nlog-5-0-preview1-ready.html).

#### Removed `Logging` section in appsettings.json

NLog decided to deprecate Microsoft's `Logging` section in the appsettings.json starting with V5. In accordance of that decision we've also transitioned to only using NLog rules for filtering logging output. Although these rules might be a bit more complex, they offer greater flexibility and control.

To get acquainted with these rules and learn how to migrate your current configuration, check out the [NLog documentation on logging rules](https://github.com/NLog/NLog/wiki/Configuration-file#rules). There's also a guide on the [new finalMinLevel attribute](https://github.com/NLog/NLog/wiki/Logging-Rules-FinalMinLevel) that you might find helpful.

#### Removed default logging targets

- **AWS Logger:** The AWS Logger, previously used for logging to CloudWatch, has been removed due to decreased usage. If you still need it, don't worry, you can easily [download it separately](https://www.nuget.org/packages/AWS.Logger.NLog). The configuration remains the same.
- **DatabaseTarget:** The DatabaseTarget is no longer part of the NLog NuGet package. If you use this target, you'll need to [download it separately](https://www.nuget.org/packages/NLog.Database) to ensure its continued functionality.

There are additional targets that have been transitioned into separate packages. Please review [this list](https://nlog-project.org/2021/08/25/nlog-5-0-preview1-ready.html#nlog-targets-extracted-into-their-own-nuget-packages) to determine if any targets you use are affected.
