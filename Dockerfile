# ================================================================================
#  Sunucu imaji: API + web sitesi tek kapsayicida (Ali karari 05.12: web'i API sunar, tek adres).
#  Render bu dosyayi kullanir. Elle:  docker build -t sikayetyonetimi .
#  Calistirma ayarlari ortam degiskenleriyle (README'de liste); imajda sir YOK.
# ================================================================================

# ---- 1) Web sitesi (React + Vite) ----
FROM node:22-alpine AS web
WORKDIR /web
COPY web/package.json web/package-lock.json ./
RUN npm ci --no-audit --no-fund
COPY web/ ./
RUN npm run build

# ---- 2) API (.NET 10) ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS api
WORKDIR /kaynak
# Once sadece proje dosyalari: paketler degismedikce bu katman onbellekten gelir (hizli derleme).
# global.json kopyalanmaz: SDK surumunu imaj belirler (gelistirme bilgisayarindaki tam surume baglanmasin).
COPY Directory.Build.props Directory.Packages.props ./
COPY src/SikayetYonetimi.Domain/SikayetYonetimi.Domain.csproj src/SikayetYonetimi.Domain/
COPY src/SikayetYonetimi.Contracts/SikayetYonetimi.Contracts.csproj src/SikayetYonetimi.Contracts/
COPY src/SikayetYonetimi.Application/SikayetYonetimi.Application.csproj src/SikayetYonetimi.Application/
COPY src/SikayetYonetimi.Infrastructure/SikayetYonetimi.Infrastructure.csproj src/SikayetYonetimi.Infrastructure/
COPY src/SikayetYonetimi.Api/SikayetYonetimi.Api.csproj src/SikayetYonetimi.Api/
RUN dotnet restore src/SikayetYonetimi.Api/SikayetYonetimi.Api.csproj
COPY src/ src/
RUN dotnet publish src/SikayetYonetimi.Api/SikayetYonetimi.Api.csproj -c Release --no-restore -o /yayin /p:UseAppHost=false

# ---- 3) Calisan imaj (sadece calisma zamani, SDK yok) ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /uygulama
COPY --from=api /yayin ./
COPY --from=web /web/dist ./wwwroot
# Render istekleri PORT degiskenindeki porta yollar (varsayilan 10000). Vekil arkasinda: gercek IP ve https basliklari.
# Log dosyasi /tmp'ye (uygulama kullanicisi yazabilir; Render'da disk kalici degil, asil log Render panelindeki konsol ciktisi).
ENV ASPNETCORE_HTTP_PORTS=10000 \
    Sunucu__VekilArkasinda=true \
    Loglama__Klasor=/tmp/loglar \
    DOTNET_gcServer=0
EXPOSE 10000
# Imajdaki hazir "app" kullanicisi: root olarak calismaz.
USER $APP_UID
ENTRYPOINT ["dotnet", "SikayetYonetimi.Api.dll"]
