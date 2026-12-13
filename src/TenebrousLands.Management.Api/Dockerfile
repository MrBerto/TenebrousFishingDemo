# Build context: the repository root (the API needs the Data and Contracts projects beside it).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /repo
COPY global.json Directory.Build.props ./
COPY src/TenebrousLands.Management.Contracts/TenebrousLands.Management.Contracts.csproj src/TenebrousLands.Management.Contracts/
COPY src/TenebrousLands.Management.Data/TenebrousLands.Management.Data.csproj src/TenebrousLands.Management.Data/
COPY src/TenebrousLands.Management.Api/TenebrousLands.Management.Api.csproj src/TenebrousLands.Management.Api/
RUN dotnet restore src/TenebrousLands.Management.Api/TenebrousLands.Management.Api.csproj
COPY src/ src/
RUN dotnet publish src/TenebrousLands.Management.Api/TenebrousLands.Management.Api.csproj --no-restore -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "TenebrousLands.Management.Api.dll"]
