# Csag.DotNet.Console

[![NuGet](https://img.shields.io/nuget/v/Csag.DotNet.Console.svg)](https://www.nuget.org/packages/Csag.DotNet.Console)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](https://github.com/collana-solutions/Csag.DotNet.Console/blob/main/LICENSE)

Csag.DotNet.Console is a library for building .NET console applications. It uses the Microsoft.Extensions.Hosting model to provide a familiar setup for dependency injection, logging, and command-line parsing.

This project works for simple CLI tools as well as longer-running console services, and supports cancellation tokens, configuration from JSON, environment variables, or command-line arguments.

> [!NOTE]
> Up to version 5.0.1 this package was published as `Neolution.DotNet.Console`. To switch, follow [Migrate from Neolution.DotNet.Console 5 to Csag.DotNet.Console 6](https://github.com/collana-solutions/Csag.DotNet.Console/blob/main/docs/migration/50-to-60.md).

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

## Migration Guides

- [Migrate from Csag.DotNet.Console 6 to 7](https://github.com/collana-solutions/Csag.DotNet.Console/blob/main/docs/migration/60-to-70.md)
- [Migrate from Neolution.DotNet.Console 5 to Csag.DotNet.Console 6](https://github.com/collana-solutions/Csag.DotNet.Console/blob/main/docs/migration/50-to-60.md)
- [Migrate from Neolution.DotNet.Console 3 to 5](https://github.com/collana-solutions/Csag.DotNet.Console/blob/main/docs/migration/30-to-50.md)
- [Migrate from Neolution.DotNet.Console 2 to 3](https://github.com/collana-solutions/Csag.DotNet.Console/blob/main/docs/migration/20-to-30.md)
- [Migrate from Neolution.DotNet.Console 1 to 2](https://github.com/collana-solutions/Csag.DotNet.Console/blob/main/docs/migration/10-to-20.md)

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

If the command line is not valid, for example with an unknown verb or an unknown option, no command runs and the exit code is 1. A request for the help screen or the version text (`--help`, `--version`) keeps the exit code 0.

### Logging

The package configures NLog from the `NLog` section of the configuration, also with the providers of `ConfigureAppConfiguration`. `Program.cs` needs no setup line: log with `DotNetConsoleLogger.Log` and end with `DotNetConsoleLogger.Shutdown()`.

Without an `NLog` section, the logger writes to the console from the level `Info` on. If NLog cannot load the section, the logger does the same and shows the error.

## Dependency Validation with `check-deps`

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

`dotnet run` applies `launchSettings.json`, which can set the environment. Add `--no-launch-profile` to prevent this.

The rules of the check:

- `check-deps` must be the only argument. Otherwise the run fails with exit code 1 and starts no command.
- The check uses `DOTNET_ENVIRONMENT`, or `Production` if the variable is not set.
- The check skips the delegates of `ConfigureAppConfiguration`, for example a secret provider, and the NLog configuration. If your composition root needs a value from such a provider, put a value that is not secret in `appsettings.json`.
- The check ends the process in `Build()`. If the registrations are valid, it writes one line to stdout and the exit code is 0. Otherwise it writes one line for each error to stderr and the exit code is 1. Its lines start with `check-deps:`, and log messages go to stderr.

### CI/CD

Run the check in the final stage of the Dockerfile, on the published files. The image build then fails if a registration is not valid:

```dockerfile
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

# Fail the image build if a registration is not valid
RUN dotnet MyApp.dll check-deps

ENTRYPOINT ["dotnet", "MyApp.dll"]
```

To check an image that is already built, run it with `check-deps`, for example in a pipeline step:

```sh
docker run --rm myapp:latest check-deps
```
