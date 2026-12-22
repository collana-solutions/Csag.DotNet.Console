namespace Csag.DotNet.Console.IntegrationTests
{
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Shouldly;
    using Xunit;

    /// <summary>
    /// Runs the dependency check of the fixture application as a process.
    /// </summary>
    public class DependencyCheckTests
    {
        /// <summary>
        /// Given valid registrations, when the dependency check runs, then it exits with code 0.
        /// </summary>
        /// <returns>The <see cref="Task"/>.</returns>
        [Fact]
        public async Task GivenValidRegistrations_WhenCheckRuns_ThenExitCodeIsZero()
        {
            // Act
            var result = await FixtureProcess.RunAsync(["check-deps"]);

            // Assert
            result.ExitCode.ShouldBe(0, result.ToString());
        }

        /// <summary>
        /// Given a broken registration, when the dependency check runs in Production, then it fails.
        /// </summary>
        /// <param name="registration">The kind of broken registration.</param>
        /// <returns>The <see cref="Task"/>.</returns>
        [Theory]
        [InlineData("missing-dependency")]
        [InlineData("circular-dependency")]
        [InlineData("scoped-in-singleton")]
        public async Task GivenBrokenRegistration_WhenCheckRunsInProduction_ThenExitCodeIsNotZero(string registration)
        {
            // Arrange
            var environment = new Dictionary<string, string?>
            {
                ["DOTNET_ENVIRONMENT"] = "Production",
                ["FIXTURE_REGISTRATION"] = registration,
            };

            // Act
            var result = await FixtureProcess.RunAsync(["check-deps"], environment);

            // Assert
            result.ExitCode.ShouldNotBe(0, result.ToString());
        }

        /// <summary>
        /// Given a registration that breaks in Production only and no environment variable, when the dependency check runs, then it fails,
        /// because the check runs in Production by default.
        /// </summary>
        /// <returns>The <see cref="Task"/>.</returns>
        [Fact]
        public async Task GivenRegistrationBrokenInProductionOnly_WhenCheckRunsWithoutEnvironment_ThenExitCodeIsNotZero()
        {
            // Arrange
            var environment = new Dictionary<string, string?>
            {
                ["FIXTURE_REGISTRATION"] = "missing-dependency",
                ["FIXTURE_REGISTRATION_ENVIRONMENT"] = "Production",
            };

            // Act
            var result = await FixtureProcess.RunAsync(["check-deps"], environment);

            // Assert
            result.ExitCode.ShouldNotBe(0, result.ToString());
        }

        /// <summary>
        /// Given a registration that breaks in Production only, when the dependency check runs in Development, then it passes.
        /// </summary>
        /// <returns>The <see cref="Task"/>.</returns>
        [Fact]
        public async Task GivenRegistrationBrokenInProductionOnly_WhenCheckRunsInDevelopment_ThenExitCodeIsZero()
        {
            // Arrange
            var environment = new Dictionary<string, string?>
            {
                ["DOTNET_ENVIRONMENT"] = "Development",
                ["FIXTURE_REGISTRATION"] = "missing-dependency",
                ["FIXTURE_REGISTRATION_ENVIRONMENT"] = "Production",
            };

            // Act
            var result = await FixtureProcess.RunAsync(["check-deps"], environment);

            // Assert
            result.ExitCode.ShouldBe(0, result.ToString());
        }
    }
}
