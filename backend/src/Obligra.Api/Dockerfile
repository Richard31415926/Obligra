# Publish with the SDK stage, then copy only the published output into the runtime image.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY backend/src/Obligra.Api/Obligra.Api.csproj backend/src/Obligra.Api/
RUN dotnet restore backend/src/Obligra.Api/Obligra.Api.csproj
COPY backend/src/Obligra.Api backend/src/Obligra.Api
WORKDIR /src/backend/src/Obligra.Api
RUN dotnet publish -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
USER root
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
COPY --from=build /app/publish .
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Obligra.Api.dll"]
