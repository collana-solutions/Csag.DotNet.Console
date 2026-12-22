namespace Csag.DotNet.Console.IntegrationTests
{
    using System.Collections.Generic;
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
        /// Given an NLog target that cannot be created and throwConfigExceptions, when the dependency check runs, then it passes,
        /// because the check loads no NLog configuration.
        /// </summary>
        /// <returns>The <see cref="Task"/>.</returns>
        [Fact]
        public async Task GivenBrokenNLogTarget_WhenCheckRuns_ThenExitCodeIsZero()
        {
            // Arrange
            var environment = new Dictionary<string, string?> { ["DOTNET_ENVIRONMENT"] = "BrokenLogging" };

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
        /// Given application code that logs before the builder exists, when the application runs, then the message appears and nothing fails.
        /// </summary>
        /// <returns>The <see cref="Task"/>.</returns>
        [Fact]
        public async Task GivenLogBeforeBuilderExists_WhenApplicationRuns_ThenMessageAppears()
        {
            // Arrange
            var environment = new Dictionary<string, string?> { ["FIXTURE_LOG_BEFORE_BUILDER"] = "true" };

            // Act
            var result = await FixtureProcess.RunAsync(["check-deps"], environment);

            // Assert
            result.ExitCode.ShouldBe(0, result.ToString());
            result.StandardOutput.ShouldContain("fixture: logged before the builder exists", Case.Sensitive, result.ToString());
        }
    }
}
