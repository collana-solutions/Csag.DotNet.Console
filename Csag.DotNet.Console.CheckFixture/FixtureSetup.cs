namespace Csag.DotNet.Console.CheckFixture
{
    using System;
    using Microsoft.Extensions.DependencyInjection;

    /// <summary>
    /// Applies the case that the environment variables of a test select.
    /// </summary>
    public static class FixtureSetup
    {
        /// <summary>
        /// Gets the line that the application writes after <see cref="DotNetConsoleBuilder.Build"/> returns.
        /// </summary>
        public static string AfterBuildMarker { get; } = "fixture: after build";

        /// <summary>
        /// Gets the variable that registers a service with a dependency that has no registration.
        /// </summary>
        public static string BrokenRegistrationVariable { get; } = "FIXTURE_BROKEN_REGISTRATION";

        /// <summary>
        /// Configures the builder for the selected case.
        /// </summary>
        /// <param name="builder">The builder.</param>
        public static void Configure(DotNetConsoleBuilder builder)
        {
            ArgumentNullException.ThrowIfNull(builder);

            builder.Services.AddTransient<IClock, SystemClock>();

            if (IsSet(BrokenRegistrationVariable))
            {
                builder.Services.AddTransient<IReportService, ReportService>();
            }
        }

        /// <summary>
        /// Determines whether an environment variable has the value <c>true</c>.
        /// </summary>
        /// <param name="name">The name of the variable.</param>
        /// <returns><c>true</c> if the variable is set; otherwise, <c>false</c>.</returns>
        private static bool IsSet(string name)
        {
            return string.Equals(Environment.GetEnvironmentVariable(name), "true", StringComparison.OrdinalIgnoreCase);
        }
    }
}
