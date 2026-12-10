# Build context: the repository root (the API needs the Contracts project beside it).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /repo
COPY global.json Directory.Build.props ./
COPY src/FishingDemo.Contracts/FishingDemo.Contracts.csproj src/FishingDemo.Contracts/
COPY src/FishingDemo.Api/FishingDemo.Api.csproj src/FishingDemo.Api/
RUN dotnet restore src/FishingDemo.Api/FishingDemo.Api.csproj
COPY src/ src/
RUN dotnet publish src/FishingDemo.Api/FishingDemo.Api.csproj --no-restore -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "FishingDemo.Api.dll"]
