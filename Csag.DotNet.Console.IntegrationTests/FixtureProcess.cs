namespace Csag.DotNet.Console.IntegrationTests
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Runs the fixture application as a process.
    /// </summary>
    internal static class FixtureProcess
    {
        /// <summary>
        /// The longest time that one run of the fixture may take.
        /// </summary>
        private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(1);

        /// <summary>
        /// Runs the fixture with the specified arguments and environment variables.
        /// </summary>
        /// <param name="arguments">The command line arguments.</param>
        /// <param name="environment">The environment variables. A variable with a <c>null</c> value gets removed.</param>
        /// <returns>The result of the run.</returns>
        public static async Task<FixtureResult> RunAsync(IEnumerable<string> arguments, IReadOnlyDictionary<string, string?>? environment = null)
        {
            var startInfo = new ProcessStartInfo(DotNetHostPath())
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                WorkingDirectory = Path.GetTempPath(),
            };

            startInfo.ArgumentList.Add(FixtureAssemblyPath());
            foreach (var argument in arguments)
            {
                startInfo.ArgumentList.Add(argument);
            }

            // The fixture must not inherit an environment name or a fixture switch from the test process.
            foreach (var name in startInfo.Environment.Keys.Where(IsControlledVariable).ToList())
            {
                startInfo.Environment.Remove(name);
            }

            foreach (var (name, value) in environment ?? new Dictionary<string, string?>())
            {
                startInfo.Environment[name] = value;
            }

            using var process = Process.Start(startInfo) ?? throw new InvalidOperationException("Could not start the fixture.");
            var standardOutput = process.StandardOutput.ReadToEndAsync();
            var standardError = process.StandardError.ReadToEndAsync();

            using var cancellation = new CancellationTokenSource(Timeout);
            try
            {
                await process.WaitForExitAsync(cancellation.Token);
            }
            catch (OperationCanceledException)
            {
                // A fixture that does not end must not outlive the test run.
                process.Kill(entireProcessTree: true);
                throw new TimeoutException($"The fixture did not end within {Timeout}.");
            }

            return new FixtureResult(process.ExitCode, await standardOutput, await standardError);
        }

        /// <summary>
        /// Determines whether the test controls the specified environment variable.
        /// </summary>
        /// <param name="name">The name of the variable.</param>
        /// <returns><c>true</c> if the variable is controlled; otherwise, <c>false</c>.</returns>
        private static bool IsControlledVariable(string name)
        {
            return name.StartsWith("FIXTURE_", StringComparison.OrdinalIgnoreCase)
                || name.Equals("DOTNET_ENVIRONMENT", StringComparison.OrdinalIgnoreCase)
                || name.Equals("ASPNETCORE_ENVIRONMENT", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Gets the path of the <c>dotnet</c> host that runs the tests.
        /// </summary>
        /// <returns>The path of the host.</returns>
        private static string DotNetHostPath()
        {
            return Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") is { Length: > 0 } path ? path : "dotnet";
        }

        /// <summary>
        /// Gets the path of the fixture assembly with the configuration and the target framework of the tests.
        /// </summary>
        /// <returns>The path of the assembly.</returns>
        private static string FixtureAssemblyPath()
        {
            // The output directory of the tests is <project>/bin/<configuration>/<target framework>/.
            var outputDirectory = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar));
            var targetFramework = outputDirectory.Name;
            var configuration = outputDirectory.Parent!.Name;
            var solutionDirectory = outputDirectory.Parent.Parent!.Parent!.Parent!.FullName;

            const string fixtureName = "Csag.DotNet.Console.CheckFixture";
            var path = Path.Combine(solutionDirectory, fixtureName, "bin", configuration, targetFramework, fixtureName + ".dll");
            return File.Exists(path) ? path : throw new FileNotFoundException("The fixture is not built.", path);
        }
    }
}
