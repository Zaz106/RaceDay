# syntax=docker/dockerfile:1

# ---- Build stage: full SDK, used only to compile and publish ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy the project file first so the restore layer is cached until dependencies change.
COPY RaceDay.Web.csproj ./
RUN dotnet restore RaceDay.Web.csproj

COPY . ./
RUN dotnet publish RaceDay.Web.csproj --configuration Release --no-restore --output /app/publish /p:UseAppHost=false

# ---- Runtime stage: ASP.NET runtime only, no SDK, runs as a non-root user ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish ./

# Listen on 8080 (non-privileged). The API is reached on the host machine by default;
# override with: docker run -e Api__BaseUrl=http://your-api-host:5248 ...
ENV ASPNETCORE_HTTP_PORTS=8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    Api__BaseUrl=http://host.docker.internal:5248
EXPOSE 8080

USER $APP_UID
ENTRYPOINT ["dotnet", "RaceDay.Web.dll"]
