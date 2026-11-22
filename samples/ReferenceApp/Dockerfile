# syntax=docker/dockerfile:1
# <snippet:docker-multistage>
# Build stage: full SDK, restore cached on project files only.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY .config/dotnet-tools.json .config/
COPY src/ReferenceApp.Domain/*.csproj src/ReferenceApp.Domain/
COPY src/ReferenceApp.Contracts/*.csproj src/ReferenceApp.Contracts/
COPY src/ReferenceApp.Application/*.csproj src/ReferenceApp.Application/
COPY src/ReferenceApp.Infrastructure/*.csproj src/ReferenceApp.Infrastructure/
COPY src/ReferenceApp.Migrations.PostgreSql/*.csproj src/ReferenceApp.Migrations.PostgreSql/
COPY src/ReferenceApp.Migrations.SqlServer/*.csproj src/ReferenceApp.Migrations.SqlServer/
COPY src/ReferenceApp.Api/*.csproj src/ReferenceApp.Api/
RUN dotnet restore src/ReferenceApp.Api/ReferenceApp.Api.csproj
COPY src/ src/
RUN dotnet publish src/ReferenceApp.Api/ReferenceApp.Api.csproj -c Release --no-restore -o /app/publish

# Migration bundle stage: a self-contained executable that applies migrations (run as a pipeline/job step, not at app start).
FROM build AS migrations
RUN dotnet tool restore \
 && dotnet restore src/ReferenceApp.Migrations.PostgreSql -r linux-x64 \
 && dotnet ef migrations bundle --project src/ReferenceApp.Migrations.PostgreSql \
      --startup-project src/ReferenceApp.Migrations.PostgreSql --self-contained -r linux-x64 -o /bundle/efbundle-postgresql

# Runtime stage: chiseled image (no shell, no package manager), runs as non-root by default.
# "-extra" adds ICU/tzdata: Microsoft.Data.SqlClient does not support invariant globalization.
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled-extra AS final
WORKDIR /app
COPY --from=build /app/publish .
USER $APP_UID
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "ReferenceApp.Api.dll"]
# </snippet:docker-multistage>
