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
- A built-in `check-deps` command to verify all services are registered correctly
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

The package sets up the logger, so `Program.cs` has no line for it. `DotNetConsoleLogger.Log` works at each point of `Main`, also in the `catch` block when `CreateDefaultBuilder` throws:

- `CreateDefaultBuilder` loads the `NLog` section of the local configuration: `appsettings.json`, the file of the environment, environment variables and the command line.
- `Build()` loads the `NLog` section again from the complete configuration, which includes the providers that you add with `ConfigureAppConfiguration`.
- If a configuration cannot be loaded, for example because a target has no credentials, the logger writes to the console and reports the error there. The application continues.
- Before `CreateDefaultBuilder`, the logger writes to the console.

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

The framework includes a built-in `check-deps` command that validates your application's dependency injection setup without running any business logic. This is particularly useful for catching DI configuration issues early.

### Why use check-deps?

- **Early Detection**: Catch dependency injection issues during build/CI rather than at runtime
- **Fast Feedback**: Validates your entire DI container setup in seconds without executing business logic
- **Confidence**: Ensures all your services can be properly constructed by the DI container
- **CI Integration**: Perfect for automated validation in your deployment pipeline

The command validates:

- All registered services can be instantiated
- No circular dependencies exist
- Service lifetimes are properly configured
- All required dependencies are registered

### What runs during the check

The application code before `Build()` runs as in a normal run, because it adds the registrations. Some startup code has side effects that do not belong in an image build, so the check leaves it out:

- The check applies no delegate of `ConfigureAppConfiguration`. Thus a secret provider, for example Azure Key Vault or Google Secret Manager, does not run.
- The check loads no NLog configuration. Thus a logging target without credentials cannot fail the check.

The local configuration stays: `appsettings.json`, the file of the environment (for example `appsettings.Production.json`), environment variables and the command line. If a registration depends on a value that only a skipped provider supplies, the check can see a different result than the real run.

The check catches no exception of the application code. If your composition root throws, the check fails.

### Result and exit code

The check ends the process in `Build()`. No application code after `Build()` runs during a check.

- If the registrations are valid, the check writes one line to stdout and exits with code 0.
- If registrations are not valid, the check writes one line for each broken registration to stderr and exits with code 1. The lines contain no stack trace.

### The reserved word

`check-deps` is a reserved word. Case is not important. If it appears in the arguments, it must be the only argument. Otherwise the run writes a message to stderr and exits with code 1, and no command runs. For this reason, no command can get the value `check-deps` as an argument.

### Environment of the check

The check runs in the environment of the run: the value of `DOTNET_ENVIRONMENT`, or `Production` if the variable is not set. The application code and the host see the same environment. The check enables the validation itself, so it does not change the environment to `Development`. To validate the registrations of another environment, run the check again with a different value of `DOTNET_ENVIRONMENT`.

### Running check-deps locally

```sh
# Validate your DI setup
dotnet run -- check-deps

# Or if you have a published/built application
myapp.exe check-deps
```

### Using check-deps in CI/CD

The `check-deps` command is especially valuable in CI/CD pipelines to catch dependency injection issues before deployment:

```yaml
# Example GitHub Actions workflow
name: CI
on: [push, pull_request]

jobs:
  validate-dependencies:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - name: Setup .NET
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '8.x'
      - name: Restore dependencies
        run: dotnet restore
      - name: Build
        run: dotnet build --no-restore
      - name: Validate DI setup
        run: dotnet run --project YourApp -- check-deps
      - name: Run tests
        run: dotnet test --no-build
```

## Migration Guides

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
