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
        /// Given a registration with a missing dependency, when the dependency check runs, then it fails.
        /// </summary>
        /// <returns>The <see cref="Task"/>.</returns>
        [Fact]
        public async Task GivenBrokenRegistration_WhenCheckRuns_ThenExitCodeIsNotZero()
        {
            // Arrange
            var environment = new Dictionary<string, string?> { ["FIXTURE_BROKEN_REGISTRATION"] = "true" };

            // Act
            var result = await FixtureProcess.RunAsync(["check-deps"], environment);

            // Assert
            result.ExitCode.ShouldNotBe(0, result.ToString());
        }
    }
}
