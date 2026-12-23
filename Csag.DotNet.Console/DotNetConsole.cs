namespace Csag.DotNet.Console
{
    using System;
    using System.Globalization;
    using System.Linq;
    using System.Reflection;
    using System.Threading;
    using System.Threading.Tasks;
    using CommandLine;
    using Csag.DotNet.Console.Abstractions;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Hosting;

    /// <summary>
    /// The console application.
    /// </summary>
    public class DotNetConsole : IDotNetConsole
    {
        /// <summary>
        /// The exit code of a run with a command line that is not valid.
        /// </summary>
        private const int CommandLineErrorExitCode = 1;

        /// <summary>
        /// The host
        /// </summary>
        private readonly IHost host;

        /// <summary>
        /// The command line parser result
        /// </summary>
        private readonly ParserResult<object> commandLineParserResult;

        /// <summary>
        /// Initializes a new instance of the <see cref="DotNetConsole"/> class.
        /// </summary>
        /// <param name="host">The host.</param>
        /// <param name="commandLineParserResult">The command line parser result.</param>
        public DotNetConsole(IHost host, ParserResult<object> commandLineParserResult)
        {
            this.host = host;
            this.commandLineParserResult = commandLineParserResult;
        }

        /// <inheritdoc />
        public IServiceProvider Services => this.host.Services;

        /// <summary>
        /// Creates the default builder.
        /// </summary>
        /// <param name="args">The arguments.</param>
        /// <returns>The <see cref="DotNetConsoleBuilder"/>.</returns>
        public static DotNetConsoleBuilder CreateDefaultBuilder(string[] args)
        {
            // Get the entry assembly of the console application. It will later be scanned to find commands and verbs and their options.
            var assembly = Assembly.GetEntryAssembly() ?? throw new DotNetConsoleException("Could not determine entry assembly");

            return DotNetConsoleBuilder.CreateBuilderInternal(assembly, null, args);
        }

        /// <summary>
        /// Creates the builder with explicitly specified assembly.
        /// This is useful when the assembly that contains the commands and verbs is not the same as the entry assembly.
        /// </summary>
        /// <param name="assembly">The assembly.</param>
        /// <param name="args">The arguments.</param>
        /// <returns> The <see cref="DotNetConsoleBuilder" />. </returns>
        public static DotNetConsoleBuilder CreateBuilderWithReference(Assembly assembly, string[] args)
        {
            ArgumentNullException.ThrowIfNull(assembly);

            return DotNetConsoleBuilder.CreateBuilderInternal(assembly, null, args);
        }

        /// <summary>
        /// Creates the builder with explicitly specified assembly and verb types.
        /// This is useful when commands and verbs are defined in different assemblies.
        /// </summary>
        /// <param name="servicesAssembly">The assembly.</param>
        /// <param name="verbTypes">The verb types.</param>
        /// <param name="args">The arguments.</param>
        /// <returns> The <see cref="DotNetConsoleBuilder" />. </returns>
        public static DotNetConsoleBuilder CreateBuilderWithReference(Assembly servicesAssembly, Type[] verbTypes, string[] args)
        {
            ArgumentNullException.ThrowIfNull(servicesAssembly);

            return DotNetConsoleBuilder.CreateBuilderInternal(servicesAssembly, verbTypes, args);
        }

        /// <inheritdoc />
        public async Task RunAsync()
        {
            using var cancellationTokenSource = new CancellationTokenSource();

            Console.CancelKeyPress += (_, e) =>
            {
                // Prevent the console from terminating immediately and instead cancel the cancellation token source.
                e.Cancel = true;
                cancellationTokenSource.Cancel();
            };

            await this.RunAsync(cancellationTokenSource.Token);
        }

        /// <summary>
        /// Runs the application. If the command line is not valid, no command runs, and this method sets
        /// <see cref="Environment.ExitCode"/> to 1. A request for the help screen or the version text is no error.
        /// </summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The <see cref="Task"/>.</returns>
        public async Task RunAsync(CancellationToken cancellationToken)
        {
            try
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (this.commandLineParserResult is NotParsed<object> notParsed)
                {
                    // The argument parser wrote its message already. A caller that reads only the exit code,
                    // for example a scheduler, must also see that no command ran.
                    if (!IsHelpOrVersionRequest(notParsed))
                    {
                        Environment.ExitCode = CommandLineErrorExitCode;
                    }

                    return;
                }

                await this.commandLineParserResult.WithParsedAsync(async options => await this.RunWithOptionsAsync(options, cancellationToken));
            }
            catch (OperationCanceledException ex)
            {
                try
                {
                    DotNetConsoleLogger.Log.Info(ex, CultureInfo.InvariantCulture, "Operation was canceled by the user.");
                }
                catch (Exception)
                {
                    // Ignore any exceptions that might occur while trying to log the cancellation
                }
            }
        }

        /// <summary>
        /// Determines whether the user asked for the help screen or the version text.
        /// The argument parser reports such a request as an error, but the user gets the requested text.
        /// </summary>
        /// <param name="notParsed">The result of the argument parser.</param>
        /// <returns><c>true</c> if the user asked for help or the version; otherwise, <c>false</c>.</returns>
        private static bool IsHelpOrVersionRequest(NotParsed<object> notParsed)
        {
            return notParsed.Errors.Any(error => error.Tag is ErrorType.HelpRequestedError or ErrorType.HelpVerbRequestedError or ErrorType.VersionRequestedError);
        }

        /// <summary>
        /// Runs the command with options asynchronously.
        /// </summary>
        /// <param name="options">The options.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns> The <see cref="Task" />. </returns>
        private async Task RunWithOptionsAsync(object options, CancellationToken cancellationToken)
        {
            // Check for cancellation before proceeding
            cancellationToken.ThrowIfCancellationRequested();

            // To support scoped services, create a scope for each command call/run.
            var scopeFactory = this.Services.GetRequiredService<IServiceScopeFactory>();
            await using var scope = scopeFactory.CreateAsyncScope();

            // Determine the type of the options object to find the corresponding command type
            var dataType = new[] { options.GetType() };
            var genericBase = typeof(IDotNetConsoleCommand<>);
            var commandType = genericBase.MakeGenericType(dataType);
            var commandEntryPointMethodInfo = commandType.GetMethod(nameof(IDotNetConsoleCommand<object>.RunAsync));

            // Resolve the command from the service provider by the determined type and invoke the entry point method (RunAsync)
            var command = scope.ServiceProvider.GetRequiredService(commandType);
            if (commandEntryPointMethodInfo != null)
            {
                // Prepare the parameters, including the cancellation token
                var parameters = new[] { options, cancellationToken };

                // Invoke the command's RunAsync method with the cancellation token
                if (commandEntryPointMethodInfo.Invoke(command, parameters) is Task commandRunTask)
                {
                    await commandRunTask;
                }
            }
        }
    }
}
