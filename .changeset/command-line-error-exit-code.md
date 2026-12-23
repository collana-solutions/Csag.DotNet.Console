---
"@collana-solutions/csag-dotnet-console": patch
---

A run with a command line that is not valid exits with code 1. Examples are an unknown verb, an unknown option, and no arguments in an application without a default verb. Before, such a run wrote the message of the argument parser and exited with code 0, so a scheduler or a pipeline saw a successful run although no command ran. A request for the help screen or the version text (`--help`, `help`, `--version`, `version`) keeps the exit code 0. `RunAsync` sets `Environment.ExitCode`: a `Main` method that returns an exit code itself replaces that value.
