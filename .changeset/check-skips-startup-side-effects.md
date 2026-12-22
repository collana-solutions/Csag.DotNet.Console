---
"@collana-solutions/csag-dotnet-console": major
---

`check-deps` applies no `ConfigureAppConfiguration` delegate and loads no NLog configuration. A secret provider that a delegate adds thus does not run in an image build, and a logging target without credentials cannot fail the check. The local configuration stays: `appsettings.json`, the file of the environment, environment variables and the command line. An exception from the application code still fails the check.
