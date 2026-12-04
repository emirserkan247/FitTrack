# Aşama 1: Build (.NET 8 SDK)
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Katman önbelleği (layer cache) için önce sadece çözüm ve proje dosyalarını kopyala
COPY FitTrack.sln ./
COPY src/FitTrack.Core/FitTrack.Core.csproj src/FitTrack.Core/
COPY src/FitTrack.Application/FitTrack.Application.csproj src/FitTrack.Application/
COPY src/FitTrack.Infrastructure/FitTrack.Infrastructure.csproj src/FitTrack.Infrastructure/
COPY src/FitTrack.API/FitTrack.API.csproj src/FitTrack.API/
RUN dotnet restore FitTrack.sln

# Tüm kaynak kodları kopyala ve Release modunda yayınla
COPY src/ src/
RUN dotnet publish src/FitTrack.API/FitTrack.API.csproj -c Release -o /app/publish /p:UseAppHost=false

# Aşama 2: Runtime (Hafif ASP.NET Core 8.0 imajı, non-root kullanıcı)
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish ./

# Güvenlik: container'ı root yerine .NET 8 yerleşik 'app' kullanıcısıyla çalıştır
USER app

ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

# Render'ın dinamik PORT değişkenini (yoksa 8080) dinle
ENTRYPOINT ["sh", "-c", "ASPNETCORE_URLS=http://0.0.0.0:${PORT:-8080} exec dotnet FitTrack.API.dll"]
