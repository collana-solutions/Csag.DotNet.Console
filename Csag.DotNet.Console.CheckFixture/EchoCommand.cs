namespace Csag.DotNet.Console.CheckFixture
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Csag.DotNet.Console.Abstractions;

    /// <summary>
    /// Writes its message, so a test can see that a command ran.
    /// </summary>
    public class EchoCommand : IDotNetConsoleCommand<EchoOptions>
    {
        /// <summary>
        /// Gets the prefix of the line that the command writes.
        /// </summary>
        public static string OutputPrefix { get; } = "fixture: echo ";

        /// <inheritdoc />
        public Task RunAsync(EchoOptions options, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(options);

            Console.WriteLine(OutputPrefix + options.Message);
            return Task.CompletedTask;
        }
    }
}
