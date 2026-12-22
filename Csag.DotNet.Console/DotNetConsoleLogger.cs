namespace Csag.DotNet.Console
{
    using System;
    using Csag.DotNet.Console.Internal;
    using Microsoft.Extensions.Configuration;
    using NLog;
    using NLog.Config;
    using NLog.Extensions.Logging;

    /// <summary>
    /// The logger of the application. The package configures it, so the application does not.
    /// </summary>
    public static class DotNetConsoleLogger
    {
        /// <summary>
        /// The logger. NLog applies each new configuration to it, so the instance never changes.
        /// </summary>
        private static readonly Logger Instance = LogManager.GetLogger(typeof(DotNetConsoleLogger).FullName!);

        /// <summary>
        /// Initializes static members of the <see cref="DotNetConsoleLogger"/> class. The runtime calls this constructor once,
        /// before the first use of a member, so the console configuration never replaces a configuration that <see cref="Load"/> applied.
        /// The builder does not exist yet, so the arguments of the process tell whether this run is a dependency check.
        /// </summary>
        static DotNetConsoleLogger()
        {
            UseConsole(standardError: DependencyCheck.IsRequested(Environment.GetCommandLineArgs()[1..]));
        }

        /// <summary>
        /// Gets the logger. Before the builder exists, the logger writes to the console: to stderr during a dependency check, else to stdout.
        /// </summary>
        public static Logger Log => Instance;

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
            }
            catch (NLogConfigurationException ex)
            {
                // After a failed load, NLog can keep a configuration with a target that does not work and that drops
                // each message without an error. The console configuration replaces it.
                UseConsole(standardError: false);
                Instance.Error(ex, "The logging configuration could not be loaded. The application logs to the console.");
            }
        }

        /// <summary>
        /// Replaces the NLog configuration with one that writes the messages from the level Info on to the console.
        /// </summary>
        /// <param name="standardError">If set to <c>true</c>, the messages go to stderr, so that stdout keeps only the result of a dependency check.</param>
        internal static void UseConsole(bool standardError)
        {
            const string layout = "${longdate}|${level:uppercase=true}|${logger}|${message:withexception=true}";

            LogManager.Setup().LoadConfiguration(builder =>
            {
                // The builder starts with the active configuration. An empty one replaces it, so that the console rule is the only rule.
                builder.Configuration = new LoggingConfiguration(builder.LogFactory);
                builder.ForLogger().FilterMinLevel(LogLevel.Info).WriteToConsole(layout, stderr: standardError);
            });
        }
    }
}
