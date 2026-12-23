namespace Csag.DotNet.Console.IntegrationTests
{
    using System.Threading.Tasks;
    using Shouldly;
    using Xunit;

    /// <summary>
    /// Runs the fixture application with command lines that start no command, to see the exit code of the process.
    /// The fixture has the verb <c>echo</c> and no default verb.
    /// </summary>
    public class CommandLineErrorTests
    {
        /// <summary>
        /// Given a command line that is not valid, when the application runs, then the exit code is 1.
        /// A caller that reads only the exit code thus sees that no command ran.
        /// </summary>
        /// <param name="arguments">The command line arguments.</param>
        /// <returns>The <see cref="Task"/>.</returns>
        [Theory]
        [InlineData("verb-that-does-not-exist")]
        [InlineData("echo", "--option-that-does-not-exist")]
        [InlineData("--option-that-does-not-exist")]
        public async Task GivenCommandLineThatIsNotValid_WhenApplicationRuns_ThenExitCodeIsOne(params string[] arguments)
        {
            // Act
            var result = await FixtureProcess.RunAsync(arguments);

            // Assert
            result.ExitCode.ShouldBe(1, result.ToString());
            result.StandardOutput.ShouldNotContain("fixture: echo", Case.Sensitive, result.ToString());
        }

        /// <summary>
        /// Given no arguments, when the application has no default verb, then the exit code is 1.
        /// </summary>
        /// <returns>The <see cref="Task"/>.</returns>
        [Fact]
        public async Task GivenNoArguments_WhenApplicationHasNoDefaultVerb_ThenExitCodeIsOne()
        {
            // Act
            var result = await FixtureProcess.RunAsync([]);

            // Assert
            result.ExitCode.ShouldBe(1, result.ToString());
        }

        /// <summary>
        /// Given a request for the help screen or the version text, when the application runs, then the exit code is 0.
        /// The argument parser reports such a request as an error, but the user gets the requested text.
        /// </summary>
        /// <param name="arguments">The command line arguments.</param>
        /// <returns>The <see cref="Task"/>.</returns>
        [Theory]
        [InlineData("--help")]
        [InlineData("help")]
        [InlineData("help", "echo")]
        [InlineData("echo", "--help")]
        [InlineData("--version")]
        [InlineData("version")]
        public async Task GivenHelpOrVersionRequest_WhenApplicationRuns_ThenExitCodeIsZero(params string[] arguments)
        {
            // Act
            var result = await FixtureProcess.RunAsync(arguments);

            // Assert
            result.ExitCode.ShouldBe(0, result.ToString());
        }

        /// <summary>
        /// Given a valid command line, when the command runs, then the exit code is 0.
        /// </summary>
        /// <returns>The <see cref="Task"/>.</returns>
        [Fact]
        public async Task GivenValidCommandLine_WhenCommandRuns_ThenExitCodeIsZero()
        {
            // Act
            var result = await FixtureProcess.RunAsync(["echo", "hello"]);

            // Assert
            result.ExitCode.ShouldBe(0, result.ToString());
            result.StandardOutput.ShouldContain("fixture: echo hello", Case.Sensitive, result.ToString());
        }
    }
}
