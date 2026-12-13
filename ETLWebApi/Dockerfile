# Build:  docker build -f ETLWebApi/Dockerfile -t etl-webapi .   (run from the repository root)
# Run:    docker run -p 8080:8080 -e ConnectionStrings__DefaultConnection="<connection string>" etl-webapi

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["ETLWebApi/ETLWebApi.csproj", "ETLWebApi/"]
RUN dotnet restore "./ETLWebApi/ETLWebApi.csproj"
COPY . .
WORKDIR "/src/ETLWebApi"
RUN dotnet build "./ETLWebApi.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./ETLWebApi.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "ETLWebApi.dll"]
