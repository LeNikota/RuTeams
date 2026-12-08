
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY global.json Directory.Build.props Directory.Packages.props RuTeams.slnx ./
COPY src/RuTeams.Domain/RuTeams.Domain.csproj src/RuTeams.Domain/
COPY src/RuTeams.Application/RuTeams.Application.csproj src/RuTeams.Application/
COPY src/RuTeams.Infrastructure/RuTeams.Infrastructure.csproj src/RuTeams.Infrastructure/
COPY src/RuTeams.Api/RuTeams.Api.csproj src/RuTeams.Api/
COPY tests/RuTeams.UnitTests/RuTeams.UnitTests.csproj tests/RuTeams.UnitTests/
COPY tests/RuTeams.IntegrationTests/RuTeams.IntegrationTests.csproj tests/RuTeams.IntegrationTests/

# # Docker cannot reach https://api.nuget.org/v3/index.json directly
# # So dotnet restore from host machine into .nutget
# COPY .nuget /root/.nuget/packages
# RUN dotnet restore src/RuTeams.Api/RuTeams.Api.csproj --source /root/.nuget/packages --no-cache
RUN dotnet restore src/RuTeams.Api/RuTeams.Api.csproj -p:Configuration=Release

COPY . .
RUN dotnet publish src/RuTeams.Api/RuTeams.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

COPY --from=build /app/publish .

RUN groupadd --system --gid 1001 ruteams \
    && useradd --system --uid 1001 --gid ruteams --home-dir /var/lib/ruteams --no-create-home ruteams \
    && mkdir -p /var/lib/ruteams/uploads \
    && chown -R ruteams:ruteams /var/lib/ruteams

USER ruteams

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "RuTeams.Api.dll"]