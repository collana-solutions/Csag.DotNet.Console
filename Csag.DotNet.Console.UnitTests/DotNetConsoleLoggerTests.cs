namespace Csag.DotNet.Console.UnitTests
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Reflection;
    using Csag.DotNet.Console.UnitTests.Fakes;
    using Csag.DotNet.Console.UnitTests.Spies;
    using Csag.DotNet.Console.UnitTests.Stubs;
    using Microsoft.Extensions.Configuration;
    using Microsoft.Extensions.DependencyInjection;
    using NLog;
    using NLog.Targets;
    using Shouldly;
    using Xunit;

    /// <summary>
    /// Tests for the logger that the package configures. NLog has one configuration for each process, so these tests do not run in parallel.
    /// </summary>
    [Collection("Non-Parallel Tests")]
    public sealed class DotNetConsoleLoggerTests : IDisposable
    {
        /// <summary>
        /// The environment variables that a test sets.
        /// </summary>
        private readonly List<string> environmentVariables = [];

        /// <summary>
        /// Initializes a new instance of the <see cref="DotNetConsoleLoggerTests"/> class.
        /// </summary>
        public DotNetConsoleLoggerTests()
        {
            LogManager.Setup().SetupExtensions(extensions => extensions.RegisterTarget<FailingTargetStub>("FailingOnInitialize"));
        }

        /// <inheritdoc />
        public void Dispose()
        {
            foreach (var name in this.environmentVariables)
            {
                Environment.SetEnvironmentVariable(name, null);
            }

            LogManager.Configuration = null;
        }

        /// <summary>
        /// Given an NLog section in the local configuration, when the builder is created, then the logger writes to its target before the build.
        /// </summary>
        [Fact]
        public void GivenNLogSectionInLocalConfiguration_WhenBuilderIsCreated_ThenLoggerWritesToItsTarget()
        {
            // Arrange
            this.SetEnvironmentVariables(MemoryTargetSettings("local", "NLog__"));

            // Act
            CreateBuilder();
            DotNetConsoleLogger.Log.Info(CultureInfo.InvariantCulture, "{0}", "before build");

            // Assert
            MemoryTargetLogs("local").ShouldContain("before build");
        }

        /// <summary>
        /// Given an NLog section from a configuration provider of the application, when the console is built, then the logger writes to its target.
        /// </summary>
        [Fact]
        public void GivenNLogSectionFromConfigurationProvider_WhenConsoleIsBuilt_ThenLoggerWritesToItsTarget()
        {
            // Arrange
            var builder = CreateBuilder();
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(MemoryTargetSettings("provided", "NLog:")));

            // Act
            builder.Build();
            DotNetConsoleLogger.Log.Info(CultureInfo.InvariantCulture, "{0}", "after build");

            // Assert
            MemoryTargetLogs("provided").ShouldContain("after build");
        }

        /// <summary>
        /// Given a local NLog target type that does not exist, when the console is built, then the logger writes each message to the console one time.
        /// </summary>
        [Fact]
        public void GivenUnknownNLogTargetInLocalConfiguration_WhenConsoleIsBuilt_ThenLoggerWritesToConsole()
        {
            // Arrange
            this.SetEnvironmentVariables(BrokenTargetSettings("TargetTypeThatDoesNotExist", "NLog__"));

            // Act
            var output = CaptureConsole(() =>
            {
                CreateBuilder().Build();
                DotNetConsoleLogger.Log.Info(CultureInfo.InvariantCulture, "{0}", "visible after fallback");
            });

            // Assert
            LinesWith(output, "visible after fallback").ShouldBe(1, output);
        }

        /// <summary>
        /// Given a local NLog target that fails on initialization, when the console is built, then the logger replaces the configuration
        /// with the console. A failed load can leave the target in the active configuration, where it drops each message.
        /// </summary>
        [Fact]
        public void GivenFailingNLogTargetInLocalConfiguration_WhenConsoleIsBuilt_ThenLoggerWritesToConsole()
        {
            // Arrange
            this.SetEnvironmentVariables(BrokenTargetSettings("FailingOnInitialize", "NLog__"));

            // Act
            var output = CaptureConsole(() =>
            {
                CreateBuilder().Build();
                DotNetConsoleLogger.Log.Info(CultureInfo.InvariantCulture, "{0}", "visible after failed load");
            });

            // Assert
            LinesWith(output, "visible after failed load").ShouldBe(1, output);
        }

        /// <summary>
        /// Given an NLog target from a configuration provider that fails on initialization, when the console is built,
        /// then the build does not fail and the logger writes to the console.
        /// </summary>
        [Fact]
        public void GivenFailingNLogTargetFromConfigurationProvider_WhenConsoleIsBuilt_ThenLoggerWritesToConsole()
        {
            // Arrange
            var builder = CreateBuilder();
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(BrokenTargetSettings("FailingOnInitialize", "NLog:")));

            // Act
            var output = CaptureConsole(() =>
            {
                builder.Build();
                DotNetConsoleLogger.Log.Info(CultureInfo.InvariantCulture, "{0}", "visible after failed reload");
            });

            // Assert
            LinesWith(output, "visible after failed reload").ShouldBe(1, output);
        }

        /// <summary>
        /// Creates a builder for the fake commands with no arguments.
        /// </summary>
        /// <returns>The builder.</returns>
        private static DotNetConsoleBuilder CreateBuilder()
        {
            var builder = DotNetConsole.CreateBuilderWithReference(Assembly.GetAssembly(typeof(DefaultCommand))!, []);
            builder.Services.AddUnitTestStubs();
            builder.Services.AddSingleton<IUnitTestLogger, UnitTestLogger>();
            return builder;
        }

        /// <summary>
        /// Creates the settings of an NLog configuration with one memory target that receives each message.
        /// </summary>
        /// <param name="targetName">The name of the memory target.</param>
        /// <param name="prefix">The prefix of the keys, for environment variables or for configuration keys.</param>
        /// <returns>The settings.</returns>
        private static Dictionary<string, string?> MemoryTargetSettings(string targetName, string prefix)
        {
            var separator = prefix.EndsWith("__", StringComparison.Ordinal) ? "__" : ":";
            return new Dictionary<string, string?>
            {
                [$"{prefix}targets{separator}{targetName}{separator}type"] = "Memory",
                [$"{prefix}targets{separator}{targetName}{separator}layout"] = "${message}",
                [$"{prefix}rules{separator}0{separator}logger"] = "*",
                [$"{prefix}rules{separator}0{separator}minLevel"] = "Trace",
                [$"{prefix}rules{separator}0{separator}writeTo"] = targetName,
            };
        }

        /// <summary>
        /// Creates the settings of an NLog configuration with one target that cannot work, and with configuration exceptions.
        /// </summary>
        /// <param name="targetType">The type of the target.</param>
        /// <param name="prefix">The prefix of the keys, for environment variables or for configuration keys.</param>
        /// <returns>The settings.</returns>
        private static Dictionary<string, string?> BrokenTargetSettings(string targetType, string prefix)
        {
            var separator = prefix.EndsWith("__", StringComparison.Ordinal) ? "__" : ":";
            return new Dictionary<string, string?>
            {
                [$"{prefix}throwConfigExceptions"] = "true",
                [$"{prefix}targets{separator}broken{separator}type"] = targetType,
                [$"{prefix}rules{separator}0{separator}logger"] = "*",
                [$"{prefix}rules{separator}0{separator}minLevel"] = "Trace",
                [$"{prefix}rules{separator}0{separator}writeTo"] = "broken",
            };
        }

        /// <summary>
        /// Gets the messages of the memory target with the specified name in the active NLog configuration.
        /// </summary>
        /// <param name="targetName">The name of the memory target.</param>
        /// <returns>The messages.</returns>
        private static IList<string> MemoryTargetLogs(string targetName)
        {
            return LogManager.Configuration?.FindTargetByName<MemoryTarget>(targetName)?.Logs ?? [];
        }

        /// <summary>
        /// Counts the lines of a text that contain a message.
        /// </summary>
        /// <param name="text">The text.</param>
        /// <param name="message">The message.</param>
        /// <returns>The number of lines.</returns>
        private static int LinesWith(string text, string message)
        {
            return text.Split('\n').Count(line => line.Contains(message, StringComparison.Ordinal));
        }

        /// <summary>
        /// Runs an action and returns what it writes to the console.
        /// </summary>
        /// <param name="action">The action.</param>
        /// <returns>The text on stdout.</returns>
        private static string CaptureConsole(Action action)
        {
            var original = System.Console.Out;
            using var writer = new StringWriter();
            System.Console.SetOut(writer);
            try
            {
                action();
                LogManager.Flush();
            }
            finally
            {
                System.Console.SetOut(original);
            }

            return writer.ToString();
        }

        /// <summary>
        /// Sets environment variables for the duration of the test.
        /// </summary>
        /// <param name="variables">The variables.</param>
        private void SetEnvironmentVariables(Dictionary<string, string?> variables)
        {
            foreach (var (name, value) in variables)
            {
                Environment.SetEnvironmentVariable(name, value);
                this.environmentVariables.Add(name);
            }
        }
    }
}
