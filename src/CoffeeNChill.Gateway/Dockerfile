FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
# Restore first so this layer is cached until the project file changes.
COPY ["CoffeeNChill.Gateway.csproj", "."]
RUN dotnet restore "CoffeeNChill.Gateway.csproj"
COPY . .
RUN dotnet publish "CoffeeNChill.Gateway.csproj" -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
# aspnet:8.0 images listen on port 8080 by default.
EXPOSE 8080
COPY --from=build /app/publish .
# Run as the non-root user provided by the base image.
USER $APP_UID
ENTRYPOINT ["dotnet", "CoffeeNChill.Gateway.dll"]
