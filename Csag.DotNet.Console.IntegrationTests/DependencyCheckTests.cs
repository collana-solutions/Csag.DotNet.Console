namespace Csag.DotNet.Console.IntegrationTests
{
    using System;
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
        /// Given valid registrations, when the dependency check runs, then it prints one line on stdout and nothing on stderr.
        /// </summary>
        /// <returns>The <see cref="Task"/>.</returns>
        [Fact]
        public async Task GivenValidRegistrations_WhenCheckRuns_ThenPrintsOneLine()
        {
            // Act
            var result = await FixtureProcess.RunAsync(["check-deps"]);

            // Assert
            result.StandardOutputLines.ShouldHaveSingleItem(result.ToString());
            result.StandardOutputLines[0].ShouldStartWith("check-deps: ", Case.Sensitive, result.ToString());
            result.StandardErrorLines.ShouldBeEmpty(result.ToString());
        }

        /// <summary>
        /// Given valid registrations, when the dependency check runs, then no application code after the build of the console runs.
        /// </summary>
        /// <returns>The <see cref="Task"/>.</returns>
        [Fact]
        public async Task GivenValidRegistrations_WhenCheckRuns_ThenCodeAfterBuildDoesNotRun()
        {
            // Act
            var result = await FixtureProcess.RunAsync(["check-deps"]);

            // Assert
            result.StandardOutput.ShouldNotContain("fixture: after build", Case.Sensitive, result.ToString());
        }

        /// <summary>
        /// Given broken registrations, when the dependency check runs, then it prints one line for each broken registration on stderr,
        /// with no stack trace, and exits with code 1.
        /// </summary>
        /// <returns>The <see cref="Task"/>.</returns>
        [Fact]
        public async Task GivenTwoBrokenRegistrations_WhenCheckRuns_ThenPrintsOneLineForEachAndExitsWithOne()
        {
            // Arrange
            var environment = new Dictionary<string, string?> { ["FIXTURE_REGISTRATION"] = "missing-dependency,scoped-in-singleton" };

            // Act
            var result = await FixtureProcess.RunAsync(["check-deps"], environment);

            // Assert
            result.ExitCode.ShouldBe(1, result.ToString());
            result.StandardErrorLines.Count.ShouldBe(2, result.ToString());
            result.StandardErrorLines.ShouldContain(line => line.Contains("ReportService", StringComparison.Ordinal), result.ToString());
            result.StandardErrorLines.ShouldContain(line => line.Contains("SingletonCache", StringComparison.Ordinal), result.ToString());
            result.StandardError.ShouldNotContain("   at ", Case.Sensitive, result.ToString());
            result.StandardOutput.ShouldNotContain("fixture: after build", Case.Sensitive, result.ToString());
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

        /// <summary>
        /// Given the reserved word in another case, when the application runs, then the dependency check runs.
        /// </summary>
        /// <returns>The <see cref="Task"/>.</returns>
        [Fact]
        public async Task GivenReservedWordInUpperCase_WhenApplicationRuns_ThenCheckRuns()
        {
            // Act
            var result = await FixtureProcess.RunAsync(["CHECK-DEPS"]);

            // Assert
            result.ExitCode.ShouldBe(0, result.ToString());
            result.StandardOutputLines.ShouldHaveSingleItem(result.ToString());
            result.StandardOutputLines[0].ShouldStartWith("check-deps: ", Case.Sensitive, result.ToString());
        }

        /// <summary>
        /// Given the reserved word with another argument before or after it, when the application runs,
        /// then it prints a message, exits with code 1, and runs no command.
        /// </summary>
        /// <param name="arguments">The arguments, separated by spaces.</param>
        /// <returns>The <see cref="Task"/>.</returns>
        [Theory]
        [InlineData("check-deps --environment Production")]
        [InlineData("echo check-deps")]
        [InlineData("--environment Production check-deps")]
        public async Task GivenReservedWordWithOtherArguments_WhenApplicationRuns_ThenFailsWithMessage(string arguments)
        {
            // Act
            var result = await FixtureProcess.RunAsync(arguments.Split(' '));

            // Assert
            result.ExitCode.ShouldBe(1, result.ToString());
            result.StandardErrorLines.ShouldHaveSingleItem(result.ToString());
            result.StandardErrorLines[0].ShouldContain("check-deps", Case.Sensitive, result.ToString());
            result.StandardOutput.ShouldNotContain("fixture: ", Case.Sensitive, result.ToString());
        }
    }
}
