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

            // A delegate that fails like a secret provider without credentials.
            if (IsEnabled("FIXTURE_THROWING_CONFIGURATION_DELEGATE"))
            {
                builder.ConfigureAppConfiguration((_, _) => throw new InvalidOperationException("fixture: the secret provider is not reachable"));
            }

            // Like a composition root that needs a value from the local configuration.
            if (IsEnabled("FIXTURE_REQUIRE_LOCAL_SETTINGS"))
            {
                RequireSetting(builder, "Fixture:BaseSetting");
                RequireSetting(builder, "Fixture:OverlaySetting");
            }

            if (IsEnabled("FIXTURE_THROW_IN_STARTUP"))
            {
                throw new InvalidOperationException("fixture: the composition root failed");
            }

            // FIXTURE_REGISTRATION selects broken registrations, separated by commas. FIXTURE_REGISTRATION_ENVIRONMENT limits them to one environment.
            var registrationEnvironment = Environment.GetEnvironmentVariable("FIXTURE_REGISTRATION_ENVIRONMENT");
            if (!string.IsNullOrEmpty(registrationEnvironment) && !string.Equals(registrationEnvironment, builder.Environment.EnvironmentName, StringComparison.Ordinal))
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
        /// Determines whether an environment variable has the value <c>true</c>.
        /// </summary>
        /// <param name="name">The name of the variable.</param>
        /// <returns><c>true</c> if the variable is set; otherwise, <c>false</c>.</returns>
        public static bool IsEnabled(string name)
        {
            return string.Equals(Environment.GetEnvironmentVariable(name), "true", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Throws if the configuration of the builder has no value for the key.
        /// </summary>
        /// <param name="builder">The builder.</param>
        /// <param name="key">The configuration key.</param>
        private static void RequireSetting(DotNetConsoleBuilder builder, string key)
        {
            if (string.IsNullOrEmpty(builder.Configuration[key]))
            {
                throw new InvalidOperationException($"fixture: the setting '{key}' is missing");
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
                default:
                    throw new ArgumentException($"fixture: '{registration}' is no kind of broken registration.", nameof(registration));
            }
        }
    }
}
