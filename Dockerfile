FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY WarDudeTaskApi.csproj ./

RUN --mount=type=cache,id=wardude-nuget,target=/root/.nuget/packages \
    dotnet restore WarDudeTaskApi.csproj

COPY . .

RUN --mount=type=cache,id=wardude-nuget,target=/root/.nuget/packages \
    dotnet publish WarDudeTaskApi.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime

WORKDIR /app

COPY --from=build /app/publish .

USER root

RUN mkdir -p /keys \
    && chown app:app /keys \
    && chmod 700 /keys

USER $APP_UID

ENV ASPNETCORE_HTTP_PORTS=8080

EXPOSE 8080

ENTRYPOINT ["dotnet", "WarDudeTaskApi.dll"]
