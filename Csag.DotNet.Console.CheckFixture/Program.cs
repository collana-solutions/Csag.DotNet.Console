namespace Csag.DotNet.Console.CheckFixture
{
    using System;
    using System.Globalization;
    using System.Threading.Tasks;

    /// <summary>
    /// The entry point of the fixture application.
    /// </summary>
    public static class Program
    {
        /// <summary>
        /// Defines the entry point of the application.
        /// </summary>
        /// <param name="args">The arguments.</param>
        /// <returns>The <see cref="Task"/>.</returns>
        public static async Task Main(string[] args)
        {
            if (FixtureSetup.IsEnabled("FIXTURE_LOG_BEFORE_BUILDER"))
            {
                DotNetConsoleLogger.Log.Info(CultureInfo.InvariantCulture, "{0}", "fixture: logged before the builder exists");
            }

            var builder = DotNetConsole.CreateDefaultBuilder(args);
            FixtureSetup.Configure(builder);

            if (FixtureSetup.IsEnabled("FIXTURE_LOG_AFTER_BUILDER"))
            {
                DotNetConsoleLogger.Log.Info(CultureInfo.InvariantCulture, "{0}", "fixture: logged after the builder exists");
                DotNetConsoleLogger.Log.Debug(CultureInfo.InvariantCulture, "{0}", "fixture: debug message after the builder exists");
            }

            var console = builder.Build();
            Console.WriteLine(FixtureSetup.AfterBuildMarker);

            await console.RunAsync();
        }
    }
}
