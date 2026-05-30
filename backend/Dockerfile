FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props BannedSymbols.txt .globalconfig ./
COPY Shared ./Shared
COPY Modules ./Modules
COPY src ./src

RUN dotnet restore src/VolleyManager.Api/VolleyManager.Api.csproj
RUN dotnet publish src/VolleyManager.Api/VolleyManager.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "VolleyManager.Api.dll"]
