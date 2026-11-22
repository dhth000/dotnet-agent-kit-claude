# Creating a test project

## Steps
1. Read the repository contract first: `global.json` (runner), `Directory.Build.props` (tests subtree), `Directory.Packages.props` (versions), naming of existing test projects.
2. Create only what is missing:
   ```bash
   dotnet new classlib -o tests/<Service>.UnitTests      # then adjust; or the xunit3 template if installed
   dotnet sln <Service>.slnx add tests/<Service>.UnitTests/<Service>.UnitTests.csproj
   dotnet add tests/<Service>.UnitTests reference src/<Service>.Domain
   ```
3. Packages via CPM (versions in `Directory.Packages.props`); shared test defaults in `tests/Directory.Build.props`:

<!-- snippet: samples/ReferenceApp/tests/Directory.Build.props#testing-project-defaults -->
```xml
<PropertyGroup>
  <OutputType>Exe</OutputType>
  <IsPackable>false</IsPackable>
  <IsTestProject>true</IsTestProject>
</PropertyGroup>
<ItemGroup>
  <PackageReference Include="xunit.v3.mtp-v2" />
  <PackageReference Include="Shouldly" />
  <PackageReference Include="Microsoft.Testing.Extensions.CodeCoverage" />
  <PackageReference Include="Microsoft.Testing.Extensions.TrxReport" />
</ItemGroup>
<ItemGroup>
  <Using Include="Xunit" />
  <Using Include="Shouldly" />
</ItemGroup>
```

4. Add one smoke test only if asked; otherwise the first real test from the TDD loop.
5. Verify: `dotnet build`, then `dotnet test --project tests/<Service>.UnitTests` shows the tests discovered and passing.

## Recommendations
- [Official] Match the runner of the existing test projects (all MTP or all VSTest per solution).
- [Official] Reference production projects with `ProjectReference`; never copy source files into tests.
- [Convention] One unit-test project per production area, one integration-test project per service, one architecture-test project.
- [Convention] Keep test-only packages out of production projects.

## Pitfalls
- [Official] Missing `OutputType Exe` for xUnit v3 → build/run errors.
- [Official] Adding `Version` attributes to `PackageReference` under CPM → NU1008.
- [Convention] A build without test discovery is not success; check the discovered count.

## Sources
- [Unit testing with dotnet test](https://learn.microsoft.com/dotnet/core/testing/unit-testing-with-dotnet-test) — 2026-11-23
- [xUnit.net v3 getting started (templates, packages)](https://xunit.net/docs/getting-started/v3/getting-started) — 2026-11-23
- [dotnet sln add](https://learn.microsoft.com/dotnet/core/tools/dotnet-sln) — 2026-11-23
- Port: SRC_MS/plugins/dotnet-test/skills/scaffold-dotnet-test-project/SKILL.md (contract-first workflow) (snapshot 2026-11-23)
