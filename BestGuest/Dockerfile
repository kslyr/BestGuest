# ---------- Етап 1: збірка ----------
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY BestGuest/BestGuest.csproj BestGuest/
RUN dotnet restore BestGuest/BestGuest.csproj
COPY BestGuest/ BestGuest/
RUN dotnet publish BestGuest/BestGuest.csproj -c Release -o /app/publish --no-restore

# ---------- Етап 2: запуск ----------
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "BestGuest.dll"]
