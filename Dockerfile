FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY global.json NuGet.Config Directory.Build.props Directory.Packages.props ./
COPY .config/dotnet-tools.json ./.config/dotnet-tools.json
COPY src/Entity/Idtp.Entity.csproj src/Entity/
COPY src/Service/Idtp.Service.csproj src/Service/
COPY src/DBAccess/Idtp.DBAccess.csproj src/DBAccess/
COPY src/Controller/Idtp.Controller.csproj src/Controller/

RUN dotnet restore src/Controller/Idtp.Controller.csproj \
    && dotnet tool restore

COPY src/ src/

RUN dotnet publish src/Controller/Idtp.Controller.csproj \
      -c Release \
      --no-restore \
      -o /app/publish \
      /p:UseAppHost=false \
    && dotnet ef migrations bundle \
      --project src/DBAccess/Idtp.DBAccess.csproj \
      --startup-project src/Controller/Idtp.Controller.csproj \
      --configuration Release \
      --self-contained false \
      -o /app/publish/efbundle

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/* \
    && mkdir -p /var/lib/idtp/uploads \
    && chown -R "$APP_UID:$APP_UID" /var/lib/idtp

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production

COPY --from=build --chown=$APP_UID:$APP_UID /app/publish ./

USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Idtp.Controller.dll"]
