namespace Csag.DotNet.Console.IntegrationTests
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// The result of one run of the fixture application.
    /// </summary>
    /// <param name="ExitCode">The exit code of the process.</param>
    /// <param name="StandardOutput">The text on stdout.</param>
    /// <param name="StandardError">The text on stderr.</param>
    internal sealed record FixtureResult(int ExitCode, string StandardOutput, string StandardError)
    {
        /// <summary>
        /// Gets the lines on stdout that are not empty.
        /// </summary>
        public IReadOnlyList<string> StandardOutputLines => Lines(this.StandardOutput);

        /// <summary>
        /// Gets the lines on stderr that are not empty.
        /// </summary>
        public IReadOnlyList<string> StandardErrorLines => Lines(this.StandardError);

        /// <inheritdoc />
        public override string ToString()
        {
            return $"exit code {this.ExitCode}\n--- stdout\n{this.StandardOutput}\n--- stderr\n{this.StandardError}";
        }

        /// <summary>
        /// Splits a text into the lines that are not empty.
        /// </summary>
        /// <param name="text">The text.</param>
        /// <returns>The lines.</returns>
        private static string[] Lines(string text)
        {
            return text.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }
    }
}
