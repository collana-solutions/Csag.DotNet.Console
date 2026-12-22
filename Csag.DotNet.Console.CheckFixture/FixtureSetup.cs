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
        /// Configures the builder for the selected case.
        /// </summary>
        /// <param name="builder">The builder.</param>
        public static void Configure(DotNetConsoleBuilder builder)
        {
            ArgumentNullException.ThrowIfNull(builder);

            builder.Services.AddTransient<IClock, SystemClock>();

            // FIXTURE_REGISTRATION selects a broken registration. FIXTURE_REGISTRATION_ENVIRONMENT limits it to one environment.
            var onlyIn = Environment.GetEnvironmentVariable("FIXTURE_REGISTRATION_ENVIRONMENT");
            if (!string.IsNullOrEmpty(onlyIn) && !string.Equals(onlyIn, builder.Environment.EnvironmentName, StringComparison.Ordinal))
            {
                return;
            }

            switch (Environment.GetEnvironmentVariable("FIXTURE_REGISTRATION"))
            {
                case "missing-dependency":
                    builder.Services.AddTransient<IReportService, ReportService>();
                    break;
                case "circular-dependency":
                    builder.Services.AddTransient<CycleStart>();
                    builder.Services.AddTransient<CycleEnd>();
                    break;
                case "scoped-in-singleton":
                    builder.Services.AddScoped<ScopedSession>();
                    builder.Services.AddSingleton<SingletonCache>();
                    break;
            }
        }
    }
}
