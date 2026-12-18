FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source
COPY Directory.Build.props ./
COPY src/HotelManagementApp.Api/*.csproj src/HotelManagementApp.Api/
COPY src/HotelManagementApp.BUS/*.csproj src/HotelManagementApp.BUS/
COPY src/HotelManagementApp.DAL/*.csproj src/HotelManagementApp.DAL/
RUN dotnet restore src/HotelManagementApp.Api
COPY src/ src/
COPY scripts/Seed-Demo.sql scripts/
RUN dotnet publish src/HotelManagementApp.Api -c Release --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "HotelManagementApp.Api.dll"]
