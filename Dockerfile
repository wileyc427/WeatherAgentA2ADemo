FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY WeatherAgents.slnx .
COPY src/WeatherAgents/WeatherAgents.csproj src/WeatherAgents/
RUN dotnet restore src/WeatherAgents/WeatherAgents.csproj

COPY src/WeatherAgents/ src/WeatherAgents/
RUN dotnet publish src/WeatherAgents/WeatherAgents.csproj \
    -c Release \
    -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "WeatherAgents.dll"]
