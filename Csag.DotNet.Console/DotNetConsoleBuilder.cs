namespace Csag.DotNet.Console
{
    using System;
    using System.Collections.Generic;
    using System.Reflection;
    using CommandLine;
    using Csag.DotNet.Console.Abstractions;
    using Csag.DotNet.Console.Internal;
    using Microsoft.Extensions.Configuration;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Hosting;

    /// <summary>
    /// The console application builder.
    /// </summary>
    public class DotNetConsoleBuilder
    {
        /// <summary>
        /// The host builder
        /// </summary>
        private readonly IHostBuilder hostBuilder;

        /// <summary>
        /// The command line parser result. It is <c>null</c> during a dependency check, because the parser does not see the reserved word.
        /// </summary>
        private readonly ParserResult<object>? commandLineParserResult;

        /// <summary>
        /// The service collection
        /// </summary>
        private readonly ServiceCollection serviceCollection = new();

        /// <summary>
        /// The configuration manager
        /// </summary>
        private readonly ConsoleConfigurationManager configurationManager;

        /// <summary>
        /// Run only to check dependencies.
        /// </summary>
        private readonly bool checkDependencies;

        /// <summary>
        /// Initializes a new instance of the <see cref="DotNetConsoleBuilder"/> class.
        /// </summary>
        /// <param name="hostBuilder">The host builder.</param>
        /// <param name="commandLineParserResult">The command line parser result, or <c>null</c> for a dependency check.</param>
        /// <param name="checkDependencies">If set to <c>true</c>, the builder is for a dependency check.</param>
        /// <param name="environment">The environment.</param>
        /// <param name="configurationBuilder">The initial configuration builder.</param>
        internal DotNetConsoleBuilder(IHostBuilder hostBuilder, ParserResult<object>? commandLineParserResult, bool checkDependencies, IHostEnvironment environment, IConfigurationBuilder configurationBuilder)
        {
            ArgumentNullException.ThrowIfNull(configurationBuilder);

            this.hostBuilder = hostBuilder;
            this.commandLineParserResult = commandLineParserResult;
            this.checkDependencies = checkDependencies;
            this.Environment = environment;

            var hostBuilderContext = new HostBuilderContext(new Dictionary<object, object>())
            {
                HostingEnvironment = environment,
                Configuration = configurationBuilder.Build(),
            };

            this.configurationManager = new ConsoleConfigurationManager(configurationBuilder, hostBuilderContext);
        }

        /// <summary>
        /// Gets information about the host environment an application is running in.
        /// </summary>
        public IHostEnvironment Environment { get; }

        /// <summary>
        /// Gets a collection of configuration providers for the application to compose. This is useful for adding new configuration sources and providers.
        /// </summary>
        public IConfiguration Configuration => this.configurationManager.Configuration;

        /// <summary>
        /// Gets the collection of services for the application to compose. This is useful for adding user provided or framework provided services.
        /// </summary>
        public IServiceCollection Services => this.serviceCollection;

        /// <summary>
        /// Adds a delegate for configuring additional configuration sources for the application.
        /// A dependency check applies no delegate, so a source with side effects (for example a secret provider) does not run during a check.
        /// </summary>
        /// <param name="configureDelegate">The delegate for configuring the configuration builder.</param>
        /// <returns>The <see cref="DotNetConsoleBuilder"/>.</returns>
        public DotNetConsoleBuilder ConfigureAppConfiguration(Action<HostBuilderContext, IConfigurationBuilder> configureDelegate)
        {
            ArgumentNullException.ThrowIfNull(configureDelegate);

            if (this.checkDependencies)
            {
                return this;
            }

            this.configurationManager.AddConfigurationDelegate(configureDelegate);
            return this;
        }

        /// <summary>
        /// Builds this instance. During a dependency check, this method does not return: it validates the
        /// registrations, writes the result, and ends the process with exit code 0 (valid) or 1 (not valid).
        /// </summary>
        /// <returns>The <see cref="DotNetConsole"/>.</returns>
        public IDotNetConsole Build()
        {
            // Copy over the services to host builder before it gets built
            this.hostBuilder.ConfigureServices(services =>
            {
                foreach (var service in this.serviceCollection)
                {
                    services.Add(service);
                }
            });

            if (this.checkDependencies)
            {
                // The check ends the process here, so no application code after Build runs during a check.
                DependencyCheck.ExitProcess(DependencyCheck.Run(this.hostBuilder, System.Console.Out, System.Console.Error));
            }

            var host = this.hostBuilder.Build();
            return new DotNetConsole(host, this.commandLineParserResult ?? throw new InvalidOperationException("The command line arguments are not parsed."));
        }

        /// <summary>
        /// Creates the default builder.
        /// </summary>
        /// <param name="assembly">The assembly.</param>
        /// <param name="verbTypes">The verb types.</param>
        /// <param name="args">The arguments.</param>
        /// <returns>
        /// The <see cref="DotNetConsoleBuilder" />.
        /// </returns>
        internal static DotNetConsoleBuilder CreateBuilderInternal(Assembly assembly, Type[]? verbTypes, string[] args)
        {
            // The reserved word must be the only argument. Each other use ends the run before any command can run.
            var checkDependencies = DependencyCheck.IsRequested(args);
            if (checkDependencies && !DependencyCheck.IsValidRequest(args))
            {
                DependencyCheck.ExitProcess(DependencyCheck.ReportInvalidRequest(System.Console.Error));
            }

            // Create configuration and environment instances that are only valid before the host is built.
            // We want to expose these as read-only properties in the DotNetConsoleBuilder.
            var environment = DotNetConsoleDefaults.CreateConsoleEnvironment(args);
            var configBuilder = DotNetConsoleDefaults.CreateConsoleConfigurationBuilder(assembly, args, environment);

            // The logger is ready before the host builder and the argument parser, so the application can log their errors.
            // A dependency check loads no NLog configuration, so a logging target cannot fail the check.
            if (checkDependencies)
            {
                DotNetConsole.Logger.UseConsole(standardError: true);
            }
            else
            {
                DotNetConsole.Logger.Load(configBuilder.Build());
            }

            // Create a HostBuilder
            var builder = ConsoleHostBuilderConfigurator.CreateConfiguredHostBuilder(assembly, args, environment, checkDependencies);

            // The argument parser does not see the reserved word, so it reports no unknown verb during a check.
            var parsedArguments = checkDependencies ? null : CommandLineProcessor.ParseArguments(assembly, verbTypes, args);
            var consoleBuilder = new DotNetConsoleBuilder(builder, parsedArguments, checkDependencies, environment, configBuilder);

            // Apply any custom configuration delegates that will be added later via ConfigureAppConfiguration
            builder.ConfigureAppConfiguration((context, configBuilder) =>
            {
                // Apply all stored configuration delegates
                foreach (var configureDelegate in consoleBuilder.configurationManager.ConfigurationDelegates)
                {
                    configureDelegate(context, configBuilder);
                }
            });

            return consoleBuilder;
        }
    }
}
