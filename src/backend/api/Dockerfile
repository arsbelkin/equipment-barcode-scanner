FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY EquipmentScanner.csproj ./
RUN dotnet restore EquipmentScanner.csproj

COPY . ./
RUN dotnet publish EquipmentScanner.csproj --configuration Release --no-restore \
    --output /out/app /p:UseAppHost=false
RUN dotnet tool install dotnet-ef --tool-path /tools --version 10.0.16
RUN ConnectionStrings__EquipmentScanner="Host=localhost;Database=design_time;Username=design_time;Password=design_time" \
    /tools/dotnet-ef migrations bundle --configuration Release --no-build --output /out/efbundle

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

RUN apt-get update \
    && apt-get install --yes --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/* \
    && mkdir /app/photos \
    && chown "$APP_UID:$APP_UID" /app/photos

COPY --from=build /out/app ./
COPY --from=build --chmod=755 /out/efbundle ./efbundle
COPY --chmod=755 docker-entrypoint.sh ./docker-entrypoint.sh

USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["/app/docker-entrypoint.sh"]
