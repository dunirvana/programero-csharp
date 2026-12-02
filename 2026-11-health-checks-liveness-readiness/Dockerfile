FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /repo
COPY . .
RUN dotnet publish src/HealthDemo -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS app
WORKDIR /app
COPY --from=build /out .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "HealthDemo.dll"]

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS tests
WORKDIR /repo
COPY . .
ENTRYPOINT ["dotnet", "test", "--project", "tests/HealthDemo.Tests"]
