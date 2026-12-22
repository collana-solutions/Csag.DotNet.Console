---
"@collana-solutions/csag-dotnet-console": major
---

During `check-deps`, `Build()` validates the registrations, disposes the host, writes the result and ends the process. It does not return, so no application code after `Build()` runs during a check. A passed check writes one line to stdout and exits with code 0. A failed check writes one line for each broken registration to stderr, with no stack trace, and exits with code 1. Before, a passed check wrote nothing and a failed check ended with an unhandled exception. This version removes the public type `NoOperationConsole`.
