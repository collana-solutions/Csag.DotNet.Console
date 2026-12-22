namespace Csag.DotNet.Console.IntegrationTests
{
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Shouldly;
    using Xunit;

    /// <summary>
    /// Runs a command of the fixture application to see the environment of the host.
    /// </summary>
    public class EnvironmentTests
    {
        /// <summary>
        /// Given an environment name, when a command runs, then the host has the environment of the builder.
        /// The dependency check uses the same host setup, so the application code and the host see the same environment there too.
        /// </summary>
        /// <returns>The <see cref="Task"/>.</returns>
        [Fact]
        public async Task GivenEnvironmentName_WhenCommandRuns_ThenHostHasThatEnvironment()
        {
            // Arrange
            var environment = new Dictionary<string, string?> { ["DOTNET_ENVIRONMENT"] = "Staging" };

            // Act
            var result = await FixtureProcess.RunAsync(["echo", "hello"], environment);

            // Assert
            result.ExitCode.ShouldBe(0, result.ToString());
            result.StandardOutput.ShouldContain("fixture: host environment Staging", Case.Sensitive, result.ToString());
        }
    }
}
