FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY global.json ./
COPY src/Saas.Gateway/Saas.Gateway.csproj src/Saas.Gateway/

RUN dotnet restore src/Saas.Gateway/Saas.Gateway.csproj

COPY src/Saas.Gateway/ src/Saas.Gateway/

RUN dotnet publish src/Saas.Gateway/Saas.Gateway.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish .

USER $APP_UID

ENTRYPOINT ["dotnet", "Saas.Gateway.dll"]
