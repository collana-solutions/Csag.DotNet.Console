---
"@collana-solutions/csag-dotnet-console": major
---

`check-deps` is a reserved word. If it appears in the arguments, it must be the only argument. Otherwise the run writes a message to stderr and exits with code 1, and no command runs. Before, `check-deps` together with other arguments went to the normal command handling. The argument parser no longer sees the word, so an application without a default verb no longer prints "Verb 'check-deps' is not recognized" during a check.
