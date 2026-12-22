namespace Csag.DotNet.Console.IntegrationTests
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Shouldly;
    using Xunit;

    /// <summary>
    /// Runs the dependency check of the fixture application with startup code that has side effects.
    /// </summary>
    public class StartupSideEffectTests
    {
        /// <summary>
        /// Given a configuration delegate that throws, when the dependency check runs, then it passes, because the check applies no delegate.
        /// </summary>
        /// <returns>The <see cref="Task"/>.</returns>
        [Fact]
        public async Task GivenThrowingConfigurationDelegate_WhenCheckRuns_ThenExitCodeIsZero()
        {
            // Arrange
            var environment = new Dictionary<string, string?> { ["FIXTURE_THROWING_CONFIGURATION_DELEGATE"] = "true" };

            // Act
            var result = await FixtureProcess.RunAsync(["check-deps"], environment);

            // Assert
            result.ExitCode.ShouldBe(0, result.ToString());
        }

        /// <summary>
        /// Given a composition root that needs values from appsettings.json and from the overlay of the environment,
        /// when the dependency check runs, then it passes, because the check keeps the local configuration.
        /// </summary>
        /// <returns>The <see cref="Task"/>.</returns>
        [Fact]
        public async Task GivenCompositionRootThatNeedsLocalSettings_WhenCheckRuns_ThenExitCodeIsZero()
        {
            // Arrange
            var environment = new Dictionary<string, string?>
            {
                ["DOTNET_ENVIRONMENT"] = "Production",
                ["FIXTURE_REQUIRE_LOCAL_SETTINGS"] = "true",
            };

            // Act
            var result = await FixtureProcess.RunAsync(["check-deps"], environment);

            // Assert
            result.ExitCode.ShouldBe(0, result.ToString());
        }

        /// <summary>
        /// Given an NLog target that cannot be created or that fails on initialization, and throwConfigExceptions,
        /// when the dependency check runs, then it passes, because the check loads no NLog configuration.
        /// </summary>
        /// <param name="environmentName">The environment whose settings file holds the broken NLog configuration.</param>
        [Theory]
        [InlineData("UnknownLogTarget")]
        [InlineData("FailingLogTarget")]
        public async Task GivenBrokenNLogTarget_WhenCheckRuns_ThenExitCodeIsZero(string environmentName)
        {
            // Arrange
            var environment = new Dictionary<string, string?> { ["DOTNET_ENVIRONMENT"] = environmentName };

            // Act
            var result = await FixtureProcess.RunAsync(["check-deps"], environment);

            // Assert
            result.ExitCode.ShouldBe(0, result.ToString());
        }

        /// <summary>
        /// Given a composition root that throws, when the dependency check runs, then it fails, because the check swallows no exception.
        /// </summary>
        /// <returns>The <see cref="Task"/>.</returns>
        [Fact]
        public async Task GivenThrowingCompositionRoot_WhenCheckRuns_ThenExitCodeIsNotZero()
        {
            // Arrange
            var environment = new Dictionary<string, string?> { ["FIXTURE_THROW_IN_STARTUP"] = "true" };

            // Act
            var result = await FixtureProcess.RunAsync(["check-deps"], environment);

            // Assert
            result.ExitCode.ShouldNotBe(0, result.ToString());
            result.StandardError.ShouldContain("fixture: the composition root failed", Case.Sensitive, result.ToString());
        }

        /// <summary>
        /// Given application code that logs before the builder exists, when the dependency check runs, then the message goes to stderr
        /// and stdout keeps the single line of the check.
        /// </summary>
        /// <returns>The <see cref="Task"/>.</returns>
        [Fact]
        public async Task GivenLogBeforeBuilderExists_WhenCheckRuns_ThenMessageGoesToStandardError()
        {
            // Arrange
            var environment = new Dictionary<string, string?> { ["FIXTURE_LOG_BEFORE_BUILDER"] = "true" };

            // Act
            var result = await FixtureProcess.RunAsync(["check-deps"], environment);

            // Assert
            result.ExitCode.ShouldBe(0, result.ToString());
            result.StandardError.ShouldContain("fixture: logged before the builder exists", Case.Sensitive, result.ToString());
            result.StandardOutputLines.ShouldHaveSingleItem(result.ToString());
        }

        /// <summary>
        /// Given application code that logs before the builder exists, when a command runs, then the message appears and nothing fails.
        /// </summary>
        /// <returns>The <see cref="Task"/>.</returns>
        [Fact]
        public async Task GivenLogBeforeBuilderExists_WhenCommandRuns_ThenMessageAppears()
        {
            // Arrange
            var environment = new Dictionary<string, string?> { ["FIXTURE_LOG_BEFORE_BUILDER"] = "true" };

            // Act
            var result = await FixtureProcess.RunAsync(["echo", "hello"], environment);

            // Assert
            result.ExitCode.ShouldBe(0, result.ToString());
            result.StandardOutput.ShouldContain("fixture: logged before the builder exists", Case.Sensitive, result.ToString());
            result.StandardOutput.ShouldContain("fixture: echo hello", Case.Sensitive, result.ToString());
        }

        /// <summary>
        /// Given application code that logs after the builder exists, when the dependency check runs,
        /// then the message goes to stderr one time.
        /// </summary>
        /// <returns>The <see cref="Task"/>.</returns>
        [Fact]
        public async Task GivenLogAfterBuilderExists_WhenCheckRuns_ThenMessageAppearsOneTime()
        {
            // Arrange
            var environment = new Dictionary<string, string?> { ["FIXTURE_LOG_AFTER_BUILDER"] = "true" };

            // Act
            var result = await FixtureProcess.RunAsync(["check-deps"], environment);

            // Assert
            result.ExitCode.ShouldBe(0, result.ToString());
            result.StandardErrorLines
                .Count(line => line.Contains("fixture: logged after the builder exists", StringComparison.Ordinal))
                .ShouldBe(1, result.ToString());
        }

        /// <summary>
        /// Given a configuration without an NLog section, when a command runs, then the console shows messages from the level Info on.
        /// </summary>
        /// <returns>The <see cref="Task"/>.</returns>
        [Fact]
        public async Task GivenNoNLogSection_WhenCommandRuns_ThenConsoleShowsMessagesFromInfoOn()
        {
            // Arrange
            var environment = new Dictionary<string, string?> { ["FIXTURE_LOG_AFTER_BUILDER"] = "true" };

            // Act
            var result = await FixtureProcess.RunAsync(["echo", "hello"], environment);

            // Assert
            result.ExitCode.ShouldBe(0, result.ToString());
            result.StandardOutput.ShouldContain("fixture: logged after the builder exists", Case.Sensitive, result.ToString());
            result.StandardOutput.ShouldNotContain("fixture: debug message", Case.Sensitive, result.ToString());
        }

        /// <summary>
        /// Given an NLog section in the local configuration, when application code logs after the builder exists,
        /// then the message goes to the target of that section.
        /// </summary>
        /// <returns>The <see cref="Task"/>.</returns>
        [Fact]
        public async Task GivenNLogSection_WhenApplicationLogsAfterBuilder_ThenMessageUsesThatSection()
        {
            // Arrange
            var environment = new Dictionary<string, string?>
            {
                ["DOTNET_ENVIRONMENT"] = "MarkedLog",
                ["FIXTURE_LOG_AFTER_BUILDER"] = "true",
            };

            // Act
            var result = await FixtureProcess.RunAsync(["echo", "hello"], environment);

            // Assert
            result.ExitCode.ShouldBe(0, result.ToString());
            result.StandardOutput.ShouldContain("fixture-nlog: fixture: logged after the builder exists", Case.Sensitive, result.ToString());
        }
    }
}
