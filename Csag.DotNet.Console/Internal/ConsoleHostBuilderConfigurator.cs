namespace Csag.DotNet.Console.Internal
{
    using System;
    using System.Reflection;
    using Csag.DotNet.Console.Abstractions;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Hosting;
    using Microsoft.Extensions.Logging;
    using NLog.Extensions.Logging;

    /// <summary>
    /// Configures the host builder for console applications.
    /// </summary>
    internal static class ConsoleHostBuilderConfigurator
    {
        /// <summary>
        /// Creates a configured host builder for console applications.
        /// </summary>
        /// <param name="assembly">The assembly to register commands from.</param>
        /// <param name="args">The command line arguments.</param>
        /// <param name="environment">The host environment.</param>
        /// <param name="checkDependencies">If set to <c>true</c>, the host is for a dependency check and gets no NLog provider.</param>
        /// <returns>A configured host builder.</returns>
        public static IHostBuilder CreateConfiguredHostBuilder(Assembly assembly, string[] args, IHostEnvironment environment, bool checkDependencies)
        {
            // The host gets the environment of the builder, so the application code and the host always see the same one.
            return Host.CreateDefaultBuilder(args)
                .UseEnvironment(environment.EnvironmentName)
                .UseContentRoot(environment.ContentRootPath)
                .ConfigureLogging((context, logging) =>
                {
                    AdjustDefaultBuilderLoggingProviders(logging);

                    // A dependency check loads no NLog configuration, so a logging target cannot fail the check.
                    if (!checkDependencies)
                    {
                        // The configuration of the host includes the providers of the application, which the first setup of the
                        // logger could not see. The logger loads it here, before the host creates its NLog provider. The provider
                        // then uses the active configuration and does not load the section again.
                        DotNetConsole.Logger.Load(context.Configuration);
                        logging.AddNLog(context.Configuration);
                    }
                })
                .ConfigureServices((_, services) =>
                {
                    RegisterCommands(services, assembly);
                });
        }

        /// <summary>
        /// Registers all commands found in the specified assembly.
        /// </summary>
        /// <param name="services">The service collection.</param>
        /// <param name="assembly">The assembly to scan for commands.</param>
        private static void RegisterCommands(IServiceCollection services, Assembly assembly)
        {
            services.Scan(selector => selector.FromAssemblies(assembly)
                .AddClasses(classes => classes.AssignableTo(typeof(IDotNetConsoleCommand<>)))
                .AsImplementedInterfaces());
        }

        /// <summary>
        /// Adjusts the default builder logging providers.
        /// </summary>
        /// <param name="logging">The logging builder.</param>
        private static void AdjustDefaultBuilderLoggingProviders(ILoggingBuilder logging)
        {
            // Remove the default logging providers
            logging.ClearProviders();

            // Re-add other logging providers that are assigned in Host.CreateDefaultBuilder
            logging.AddDebug();
            logging.AddEventSourceLogger();

            if (OperatingSystem.IsWindows())
            {
                // Add the EventLogLoggerProvider on windows machines
                logging.AddEventLog();
            }
        }
    }
}
