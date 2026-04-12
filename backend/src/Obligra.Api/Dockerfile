FROM mcr.microsoft.com/dotnet/sdk:10.0-preview AS build
WORKDIR /src
COPY backend/src/Obligra.Api/Obligra.Api.csproj backend/src/Obligra.Api/
RUN dotnet restore backend/src/Obligra.Api/Obligra.Api.csproj
COPY backend/src/Obligra.Api backend/src/Obligra.Api
WORKDIR /src/backend/src/Obligra.Api
RUN dotnet publish -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0-preview
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "Obligra.Api.dll"]
