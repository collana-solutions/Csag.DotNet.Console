namespace Csag.DotNet.Console.Internal
{
    using System;
    using System.IO;
    using System.Linq;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Hosting;

    /// <summary>
    /// Runs the dependency check: it builds the host with the registration validation and reports the result.
    /// </summary>
    internal static class DependencyCheck
    {
        /// <summary>
        /// The exit code of a passed check.
        /// </summary>
        public const int PassedExitCode = 0;

        /// <summary>
        /// The exit code of a failed check.
        /// </summary>
        public const int FailedExitCode = 1;

        /// <summary>
        /// The reserved word that requests the check.
        /// </summary>
        public const string ReservedWord = "check-deps";

        /// <summary>
        /// The prefix of each line that the check writes.
        /// </summary>
        private const string OutputPrefix = ReservedWord + ": ";

        /// <summary>
        /// Determines whether the arguments contain the reserved word. This is the only test for a dependency check.
        /// </summary>
        /// <param name="args">The command line arguments.</param>
        /// <returns><c>true</c> if the arguments contain the reserved word; otherwise, <c>false</c>.</returns>
        public static bool IsRequested(string[] args)
        {
            return args.Any(argument => string.Equals(argument, ReservedWord, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Determines whether the reserved word is the only argument. Each other use of the word is an error.
        /// </summary>
        /// <param name="args">The command line arguments.</param>
        /// <returns><c>true</c> if the reserved word is the only argument; otherwise, <c>false</c>.</returns>
        public static bool IsValidRequest(string[] args)
        {
            return args.Length == 1 && IsRequested(args);
        }

        /// <summary>
        /// Writes the message for arguments that use the reserved word together with other arguments.
        /// </summary>
        /// <param name="error">The writer for the message.</param>
        /// <returns>The exit code of the failed run.</returns>
        public static int ReportInvalidRequest(TextWriter error)
        {
            error.WriteLine(OutputPrefix + "the word '" + ReservedWord + "' is reserved for the dependency check and must be the only argument.");
            return FailedExitCode;
        }

        /// <summary>
        /// Ends the process with the specified exit code.
        /// </summary>
        /// <param name="exitCode">The exit code.</param>
        public static void ExitProcess(int exitCode)
        {
            System.Console.Out.Flush();
            System.Console.Error.Flush();

#pragma warning disable S1147 // The check must end the process: the result must not depend on application code that comes after.
            Environment.Exit(exitCode);
#pragma warning restore S1147
        }

        /// <summary>
        /// Builds the host with the registration validation, disposes it, and writes the result.
        /// </summary>
        /// <param name="hostBuilder">The host builder with the registrations of the application.</param>
        /// <param name="output">The writer for the result of a passed check.</param>
        /// <param name="error">The writer for the broken registrations of a failed check.</param>
        /// <returns>The exit code of the check.</returns>
        public static int Run(IHostBuilder hostBuilder, TextWriter output, TextWriter error)
        {
            // The host builder enables this validation in the Development environment only. The check enables it
            // in each environment. The host builder keeps the last provider options, so this call must come last.
            hostBuilder.UseDefaultServiceProvider(options =>
            {
                options.ValidateScopes = true;
                options.ValidateOnBuild = true;
            });

            try
            {
                using var host = hostBuilder.Build();
            }
            catch (AggregateException ex) when (ex.InnerExceptions.All(inner => inner is InvalidOperationException))
            {
                // The service provider reports each broken registration as one inner exception.
                foreach (var inner in ex.InnerExceptions)
                {
                    error.WriteLine(OutputPrefix + SingleLine(inner.Message));
                }

                return FailedExitCode;
            }

            output.WriteLine(OutputPrefix + "the service registrations are valid.");
            return PassedExitCode;
        }

        /// <summary>
        /// Joins the lines of a message into one line.
        /// </summary>
        /// <param name="message">The message.</param>
        /// <returns>The message on one line.</returns>
        private static string SingleLine(string message)
        {
            return string.Join(' ', message.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        }
    }
}
