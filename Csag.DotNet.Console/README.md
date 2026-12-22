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
- A built-in dependency check, `check-deps`, that validates the service registrations in an image build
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

The package configures the logger, so `Program.cs` has no line for it. `DotNetConsoleLogger.Log` works at each point of `Main`, also in the `catch` block when `CreateDefaultBuilder` throws:

- `CreateDefaultBuilder` loads the `NLog` section of the local configuration: `appsettings.json`, the file of the environment, environment variables and the command line.
- `Build()` loads the `NLog` section again from the complete configuration, which includes the providers that you add with `ConfigureAppConfiguration`.
- If NLog cannot load a configuration, for example because a target has no credentials, the logger writes to the console and reports the error there. The application continues.
- Before `CreateDefaultBuilder`, the logger writes to the console.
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

The package has a built-in dependency check. Run the application with the single argument `check-deps`, and the check validates the service registrations of the application without a command. Use it in the image build, so that an image with broken registrations does not reach a registry.

ASP.NET Core and the generic host validate the registrations only in the `Development` environment. The dependency check gives a console application the same validation (`ValidateOnBuild` and `ValidateScopes`) in each environment.

### What the check finds

The validation examines the constructor of each service that you register by its type. It creates no instance.

The check finds these errors:

- A constructor parameter that has no registration. This includes keyed services with `[FromKeyedServices]`.
- A circular dependency between constructors.
- A singleton that consumes a scoped service through its constructor.
- A service that has no usable constructor, or more than one constructor that can be used.

The check does not find these errors:

- Errors behind a registration with a factory, for example `services.AddSingleton<IService>(provider => ...)`.
- Errors in an open generic registration that no closed service uses.
- Services that code gets from `IServiceProvider` or creates with `ActivatorUtilities`.
- A constructor that throws an exception.
- Options values that are not valid. The check runs no options validation.

### Running the check

```sh
dotnet MyApp.dll check-deps
```

The recommended place is the final stage of the Dockerfile, after the copy of the published files. The check then validates the same files and the same runtime image that you deploy:

```dockerfile
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

# Fail the image build if a registration is not valid
RUN dotnet MyApp.dll check-deps

ENTRYPOINT ["dotnet", "MyApp.dll"]
```

Set no environment variable for the check. It then validates the registrations of `Production`, which the image uses.

### Environment of the check

The check runs in the environment of the run: the value of `DOTNET_ENVIRONMENT`, or `Production` if the variable is not set. The application code and the host see the same environment. The check enables the validation itself, so it does not change the environment to `Development`. To validate the registrations of another environment, run the check again with a different value of `DOTNET_ENVIRONMENT`.

### What runs during the check

The application code before `Build()` runs as in a normal run, because it adds the registrations. Some startup code has side effects that do not belong in an image build, so the check leaves it out:

- The check applies no delegate of `ConfigureAppConfiguration`. Thus a secret provider, for example Azure Key Vault or Google Secret Manager, does not run.
- The check loads no NLog configuration, and `DotNetConsoleLogger` writes to stderr. Thus a logging target without credentials cannot fail the check, and stdout holds only the result of the check.

The local configuration stays: `appsettings.json`, the file of the environment (for example `appsettings.Production.json`), environment variables and the command line. If a registration depends on a value that only a skipped provider supplies, the check can see a different result than the real run. If your composition root needs a value, for example a connection string, put a value that is not secret in `appsettings.json`.

The check catches no exception of the application code. If your composition root throws, the check fails.

### Result and exit code

The check ends the process in `Build()`. No application code after `Build()` runs during a check.

- If the registrations are valid, the check writes one line to stdout and exits with code 0.
- If registrations are not valid, the check writes one line for each broken registration to stderr and exits with code 1. The lines contain no stack trace.

```text
check-deps: Error while validating the service descriptor 'ServiceType: MyApp.IReportService Lifetime: Transient ImplementationType: MyApp.ReportService': Unable to resolve service for type 'MyApp.IClock' while attempting to activate 'MyApp.ReportService'.
```

### The reserved word

`check-deps` is a reserved word. Case is not important. If it appears in the arguments, it must be the only argument. Otherwise the run writes a message to stderr and exits with code 1, and no command runs. For this reason, no command can get the value `check-deps` as an argument.

## Migration Guides

### Migrate to 7.0

Version 7.0 changes the dependency check and the configuration of the logger. Examine each application that references the package: the guide names known workarounds, but other applications can have more.

**Target frameworks.** The package targets `net8.0` and `net10.0`. The `net6.0` target is gone. On .NET 10, the package brings the 10.0 Microsoft.Extensions packages. You can remove explicit references that only lift these packages to 10.0, for example `Microsoft.Extensions.Hosting` or `Microsoft.Extensions.DependencyModel`.

**Logger.** Version 7.0 removes `DotNetConsoleLogger.Initialize`. Delete the call in `Program.cs`. The package loads the `NLog` section itself, also from the providers of `ConfigureAppConfiguration`. If your `Program.cs` loads NLog itself, for example with `LogManager.Setup().LoadConfigurationFromSection(...)`, replace it with `DotNetConsoleLogger.Log`, as the example in [Getting Started](#getting-started) shows. Only then does the dependency check load no NLog configuration.

**Environment of the check.** The check runs in the environment of the run, not in `Development`. In an image build without `DOTNET_ENVIRONMENT`, it now validates the registrations of `Production`. If your composition root registers other services in `Development`, the check result can change.

**What runs during the check.** The check applies no delegate of `ConfigureAppConfiguration` and loads no NLog configuration. If your composition root needs a value from such a provider, the check now fails. Put a value that is not secret in `appsettings.json`.

**End of the check.** During a check, `Build()` does not return: it ends the process with exit code 0 or 1. Code after `Build()` does not run during a check. Version 7.0 removes the public type `NoOperationConsole`.

**Reserved word.** `check-deps` must be the only argument. A line such as `check-deps --environment Production` now fails with exit code 1. Set the environment with `DOTNET_ENVIRONMENT`.

These workarounds are no longer necessary:

- A copy of the test for `check-deps` in `Program.cs`, which skips code after `Build()` during a check. Delete it.
- Moving or editing `appsettings.json` before the check, so that an NLog target does not fail. Delete the step after you move to `DotNetConsoleLogger`.
- `DOTNET_ENVIRONMENT` with an environment that has no settings file, so that the check does not reach a secret provider. The check skips the providers of `ConfigureAppConfiguration` now. The variable still works, and the check now really runs in that environment.
- `dotnet run ... -- check-deps` in the build stage. It still works, but `dotnet run` applies `launchSettings.json`. Run the check on the published files in the final stage.

If your project uses a 5.1.0 beta of `Neolution.DotNet.Console`, first follow [Migrate from Neolution.DotNet.Console to Csag.DotNet.Console](#migrate-from-neolutiondotnetconsole-to-csagdotnetconsole), then this guide.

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
