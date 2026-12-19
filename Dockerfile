FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/OnlineLibrary.Api/OnlineLibrary.Api.csproj src/OnlineLibrary.Api/
RUN dotnet restore src/OnlineLibrary.Api/OnlineLibrary.Api.csproj

COPY migrations/ migrations/
COPY src/OnlineLibrary.Api/ src/OnlineLibrary.Api/
RUN dotnet publish src/OnlineLibrary.Api/OnlineLibrary.Api.csproj -c Release -o /app/publish /p:UseAppHost=false --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

EXPOSE 8080
ENV ASPNETCORE_HTTP_PORTS=8080

COPY --from=build /app/publish .
COPY --from=build /src/migrations ./migrations

USER $APP_UID
ENTRYPOINT ["dotnet", "OnlineLibrary.Api.dll"]
