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

            // FIXTURE_REGISTRATION selects broken registrations, separated by commas. FIXTURE_REGISTRATION_ENVIRONMENT limits them to one environment.
            var onlyIn = Environment.GetEnvironmentVariable("FIXTURE_REGISTRATION_ENVIRONMENT");
            if (!string.IsNullOrEmpty(onlyIn) && !string.Equals(onlyIn, builder.Environment.EnvironmentName, StringComparison.Ordinal))
            {
                return;
            }

            var registrations = Environment.GetEnvironmentVariable("FIXTURE_REGISTRATION") ?? string.Empty;
            foreach (var registration in registrations.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                AddBrokenRegistration(builder.Services, registration);
            }
        }

        /// <summary>
        /// Adds the specified kind of broken registration.
        /// </summary>
        /// <param name="services">The services.</param>
        /// <param name="registration">The kind of broken registration.</param>
        private static void AddBrokenRegistration(IServiceCollection services, string registration)
        {
            switch (registration)
            {
                case "missing-dependency":
                    services.AddTransient<IReportService, ReportService>();
                    break;
                case "circular-dependency":
                    services.AddTransient<CycleStart>();
                    services.AddTransient<CycleEnd>();
                    break;
                case "scoped-in-singleton":
                    services.AddScoped<ScopedSession>();
                    services.AddSingleton<SingletonCache>();
                    break;
            }
        }
    }
}
