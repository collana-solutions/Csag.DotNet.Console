namespace Csag.DotNet.Console.CheckFixture
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Csag.DotNet.Console.Abstractions;
    using Microsoft.Extensions.Hosting;

    /// <summary>
    /// Writes the environment of the host and its message, so a test can see that a command ran.
    /// </summary>
    public class EchoCommand : IDotNetConsoleCommand<EchoOptions>
    {
        /// <summary>
        /// The environment of the host.
        /// </summary>
        private readonly IHostEnvironment environment;

        /// <summary>
        /// Initializes a new instance of the <see cref="EchoCommand"/> class.
        /// </summary>
        /// <param name="environment">The environment of the host.</param>
        public EchoCommand(IHostEnvironment environment)
        {
            this.environment = environment;
        }

        /// <inheritdoc />
        public Task RunAsync(EchoOptions options, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(options);

            Console.WriteLine("fixture: host environment " + this.environment.EnvironmentName);
            Console.WriteLine("fixture: echo " + options.Message);
            return Task.CompletedTask;
        }
    }
}
