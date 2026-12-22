---
"@collana-solutions/csag-dotnet-console": major
---

`check-deps` runs in the environment of the run: `DOTNET_ENVIRONMENT`, or `Production` if the variable is not set. Before, the host of the check always ran as `Development`, while the application code saw the real environment. The check now enables the registration validation itself (`ValidateOnBuild` and `ValidateScopes`), so it validates the registrations of the environment that the application really uses. The host of a normal run also gets the environment of the builder explicitly.
