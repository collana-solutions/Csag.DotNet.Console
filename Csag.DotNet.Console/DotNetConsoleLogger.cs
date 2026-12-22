namespace Csag.DotNet.Console
{
    using System;
    using Microsoft.Extensions.Configuration;
    using NLog;
    using NLog.Config;
    using NLog.Extensions.Logging;
    using NLog.Targets;

    /// <summary>
    /// The logger of the application. The package sets it up: the application does not configure it.
    /// </summary>
    /// <remarks>
    /// The builder loads the NLog configuration from the local configuration. <see cref="DotNetConsoleBuilder.Build"/> loads it
    /// again from the configuration of the host, which includes the providers of the application. If a configuration
    /// cannot be loaded, the logger writes to the console and reports the error there. A dependency check loads no NLog
    /// configuration and writes to the console.
    /// </remarks>
    public static class DotNetConsoleLogger
    {
        /// <summary>
        /// The lock for the creation of the logger.
        /// </summary>
        private static readonly object SyncRoot = new();

        /// <summary>
        /// The logger, or <c>null</c> before the first use.
        /// </summary>
        private static Logger? logger;

        /// <summary>
        /// Gets the logger. Before the builder exists, the logger writes to the console.
        /// </summary>
        public static Logger Log
        {
            get
            {
                if (logger is null)
                {
                    lock (SyncRoot)
                    {
                        if (logger is null)
                        {
                            UseConsole();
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
        /// If the configuration cannot be loaded, the logger writes to the console and reports the error there.
        /// </summary>
        /// <param name="configuration">The configuration.</param>
        internal static void Load(IConfiguration configuration)
        {
            try
            {
                LogManager.Setup().LoadConfigurationFromSection(configuration);
                logger = LogManager.GetLogger(typeof(DotNetConsoleLogger).FullName!);
            }
#pragma warning disable CA1031 // A logging configuration that cannot be loaded must not stop the application.
            catch (Exception ex)
#pragma warning restore CA1031
            {
                // After a failed load, NLog can keep a configuration with a target that does not work and that drops
                // each message without an error. The console configuration replaces it.
                UseConsole();
                logger!.Error(ex, "The logging configuration could not be loaded. The application logs to the console.");
            }
        }

        /// <summary>
        /// Replaces the NLog configuration with one that writes each message to the console.
        /// </summary>
        internal static void UseConsole()
        {
            var configuration = new LoggingConfiguration();
#pragma warning disable CA2000 // The NLog configuration owns the target and closes it when a new configuration replaces it.
            configuration.AddRuleForAllLevels(new ConsoleTarget("console")
            {
                Layout = "${longdate}|${level:uppercase=true}|${logger}|${message:withexception=true}",
            });
#pragma warning restore CA2000

            LogManager.Configuration = configuration;
            logger = LogManager.GetLogger(typeof(DotNetConsoleLogger).FullName!);
        }
    }
}
