namespace Csag.DotNet.Console
{
    using System;
    using Csag.DotNet.Console.Internal;
    using Microsoft.Extensions.Configuration;
    using NLog;
    using NLog.Config;
    using NLog.Extensions.Logging;
    using NLog.Targets;

    /// <content>
    /// The logger of the application.
    /// </content>
    public partial class DotNetConsole
    {
        /// <summary>
        /// The logger of the application. The package configures it, so the application does not.
        /// </summary>
        /// <remarks>
        /// The builder loads the NLog configuration from the local configuration. <see cref="DotNetConsoleBuilder.Build"/> loads it
        /// again from the configuration of the host, which includes the providers of the application. If NLog cannot load
        /// a configuration, the logger writes to the console and reports the error there. A dependency check loads no NLog
        /// configuration and writes to stderr.
        /// </remarks>
        public static class Logger
        {
            /// <summary>
            /// The lock for the creation of the logger.
            /// </summary>
            private static readonly object SyncRoot = new();

            /// <summary>
            /// The logger, or <c>null</c> before the first use.
            /// </summary>
            private static NLog.Logger? logger;

            /// <summary>
            /// Gets the logger. Before the builder exists, the logger writes to the console: to stderr during a dependency check, else to stdout.
            /// </summary>
            public static NLog.Logger Log
            {
                get
                {
                    if (logger is null)
                    {
                        lock (SyncRoot)
                        {
                            if (logger is null)
                            {
                                // The builder does not exist yet, so the arguments of the process tell whether this run is a dependency check.
                                UseConsole(standardError: DependencyCheck.IsRequested(Environment.GetCommandLineArgs()[1..]));
                            }
                        }
                    }

                    return logger!;
                }
            }

            /// <summary>
            /// Ensures the logger flushes messages and shuts down internal timers.
            /// </summary>
            public static void Shutdown()
            {
                LogManager.Shutdown();
            }

            /// <summary>
            /// Loads the NLog configuration from the <c>NLog</c> section of the specified configuration.
            /// If NLog cannot load the configuration, the logger writes to the console and reports the error there.
            /// </summary>
            /// <param name="configuration">The configuration.</param>
            internal static void Load(IConfiguration configuration)
            {
                try
                {
                    LogManager.Setup().LoadConfigurationFromSection(configuration);
                    logger = LogManager.GetLogger(typeof(DotNetConsole).FullName!);
                }
    #pragma warning disable CA1031 // A logging configuration that cannot be loaded must not stop the application.
                catch (Exception ex)
    #pragma warning restore CA1031
                {
                    // After a failed load, NLog can keep a configuration with a target that does not work and that drops
                    // each message without an error. The console configuration replaces it.
                    UseConsole(standardError: false);
                    logger!.Error(ex, "The logging configuration could not be loaded. The application logs to the console.");
                }
            }

            /// <summary>
            /// Replaces the NLog configuration with one that writes each message to the console.
            /// </summary>
            /// <param name="standardError">If set to <c>true</c>, the messages go to stderr, so that stdout keeps only the result of a dependency check.</param>
            internal static void UseConsole(bool standardError)
            {
                var configuration = new LoggingConfiguration();
    #pragma warning disable CA2000 // The NLog configuration owns the target and closes it when a new configuration replaces it.
                configuration.AddRuleForAllLevels(new ConsoleTarget("console")
                {
                    Layout = "${longdate}|${level:uppercase=true}|${logger}|${message:withexception=true}",
                    StdErr = standardError,
                });
    #pragma warning restore CA2000

                LogManager.Configuration = configuration;
                logger = LogManager.GetLogger(typeof(DotNetConsole).FullName!);
            }
        }
    }
}
