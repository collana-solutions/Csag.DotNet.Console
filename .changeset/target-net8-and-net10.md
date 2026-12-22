---
"@collana-solutions/csag-dotnet-console": major
---

The package targets `net8.0` and `net10.0`. Each target uses the Microsoft.Extensions packages of its own .NET release: 8.0 for `net8.0`, 10.0 for `net10.0`. An application on .NET 10 thus needs no explicit references to lift these packages to supported versions. The `net6.0` target is gone, because .NET 6 is out of support.
