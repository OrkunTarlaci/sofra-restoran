# Sofra restoran sistemi: Linux konteynerinde çalıştırmak için (Render, Railway, Fly.io vb.)

# 1) Derleme
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS derleme
WORKDIR /kaynak
COPY RestoranSistemi.csproj .
RUN dotnet restore
COPY . .
RUN dotnet publish -c Release -o /yayin --no-restore

# 2) Çalıştırma
FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
COPY --from=derleme /yayin .

# Veritabanı ve yüklenen fotoğraflar için yazılabilir klasörler; uygulama yetkisiz kullanıcıyla çalışır.
RUN mkdir -p /app/veri /app/wwwroot/uploads && chown -R $APP_UID /app/veri /app/wwwroot
USER $APP_UID

ENV ASPNETCORE_ENVIRONMENT=Production \
    ConnectionStrings__VarsayilanBaglanti="Data Source=/app/veri/restoran.db"

# Barındırma servisi portu PORT değişkeniyle verir (Render: 10000); verilmezse 8080.
EXPOSE 8080
ENTRYPOINT ["sh", "-c", "ASPNETCORE_URLS=http://+:${PORT:-8080} exec dotnet RestoranSistemi.dll"]
