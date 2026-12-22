namespace Csag.DotNet.Console.IntegrationTests
{
    /// <summary>
    /// The result of one run of the fixture application.
    /// </summary>
    /// <param name="ExitCode">The exit code of the process.</param>
    /// <param name="StandardOutput">The text on stdout.</param>
    /// <param name="StandardError">The text on stderr.</param>
    internal sealed record FixtureResult(int ExitCode, string StandardOutput, string StandardError)
    {
        /// <inheritdoc />
        public override string ToString()
        {
            return $"exit code {this.ExitCode}\n--- stdout\n{this.StandardOutput}\n--- stderr\n{this.StandardError}";
        }
    }
}
