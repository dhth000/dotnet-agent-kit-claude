# SDK container publishing

Since .NET 7, `dotnet publish -t:PublishContainer` builds an OCI image without a Dockerfile (Docker/Podman needed only to run it).

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Api/ReferenceApp.Api.csproj#sdk-container-properties -->
```xml
<!-- dotnet publish /t:PublishContainer builds an image without a Dockerfile. -->
<PropertyGroup>
  <ContainerRepository>referenceapp-api</ContainerRepository>
  <!-- Ubuntu chiseled: no shell or package manager, non-root user by default. -->
  <ContainerFamily>noble-chiseled</ContainerFamily>
</PropertyGroup>
<ItemGroup>
  <ContainerPort Include="8080" Type="tcp" />
</ItemGroup>
```

```bash
# local daemon
dotnet publish src/ReferenceApp.Api -c Release -t:PublishContainer -p:ContainerImageTag=dev
# no daemon (CI agent without Docker): tarball, load or scan later
dotnet publish src/ReferenceApp.Api -c Release -t:PublishContainer \
  -p:ContainerArchiveOutputPath=artifacts/referenceapp-api.tar.gz -p:ContainerImageTag=$(Build.BuildId)
# push to a registry
dotnet publish src/ReferenceApp.Api -c Release -t:PublishContainer \
  -p:ContainerRegistry=myregistry.azurecr.io -p:ContainerImageTags='"1.4.0;latest"'
```

| Property | Purpose |
|---|---|
| `ContainerRepository` | image name (default: assembly name) |
| `ContainerFamily` | base image variant (`noble-chiseled`, `alpine`) |
| `ContainerBaseImage` | full override of the base image |
| `ContainerImageTag` / `ContainerImageTags` | tag(s); not both (CONTAINER2008) |
| `ContainerRegistry` | push target |
| `ContainerArchiveOutputPath` | write a `.tar.gz` instead of pushing |
| `ContainerPort` items | exposed ports |
| `ContainerRuntimeIdentifiers` | multi-arch image index |

## Recommendations
- [Official] Set the tag explicitly in CI; since .NET 8 the default tag is `latest`.
- [Official] Use `ContainerFamily` for chiseled images instead of hardcoding a base image.
- [Official] Use `ContainerArchiveOutputPath` on agents without a daemon and for image scanning.
- [Convention] Use a Dockerfile instead when you need extra build targets (migration bundle), OS packages or `RUN` steps.

## Pitfalls
- [Official] No `RUN` instructions; anything beyond copying the app needs a custom base image or a Dockerfile.
- [Official] Setting `ContainerImageTag` and `ContainerImageTags` together fails.
- [Official] Windows images need an explicit `ContainerBaseImage`.

## Sources
- [Containerize a .NET app with dotnet publish](https://learn.microsoft.com/dotnet/core/containers/sdk-publish) — .NET 10 — 2026-11-23
- [Container publish configuration reference](https://learn.microsoft.com/dotnet/core/containers/publish-configuration) — 2026-11-23
- [dotnet/sdk-container-builds: customization](https://github.com/dotnet/sdk-container-builds/blob/main/docs/ContainerCustomization.md) — 2026-11-23
- Port: SRC_AARON/skills/sdk-container-publishing/** (output modes, key facts, troubleshooting; company-specific registry examples removed) (snapshot 2026-11-23)
