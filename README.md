# Şikayet Yönetim Sistemi

[![CI](https://github.com/Ali-Istanbullu/YMH219-SikayetYonetimi/actions/workflows/ci.yml/badge.svg)](https://github.com/Ali-Istanbullu/YMH219-SikayetYonetimi/actions/workflows/ci.yml)

<p align="center"><img src="assets/sikayetyonetimi.png" width="96" alt="Şikayet Yönetimi ikonu"></p>

Vatandaşların web sitesinden şikayet gönderdiği, kurum çalışanlarının ve yöneticilerin masaüstü uygulamasından bu
şikayetleri canlı olarak alıp çözdüğü bir sistem. Tek bir REST API (ASP.NET Core) iki istemciye de hizmet verir;
veriler PostgreSQL'de durur. **YMH219 Nesne Tabanlı Programlama**, dönem sonu projesi.

**Ali İstanbullu, 250542019**

**Canlı site:** https://sikayet-yonetimi.onrender.com (ücretsiz sunucu: 15 dakika istek gelmezse uyur, ilk açılış ~30 sn)

## Ekran Görüntüleri

Web sitesi, örnek verilerle (yerel geliştirme ortamı; canlı sitede aynı arayüz).

| Şikayetlerim | Şikayet detayı: mesajlar ve nihai çözüm |
|---|---|
| ![Şikayetlerim](docs/screenshots/web-sikayetlerim.png) | ![Şikayet detayı](docs/screenshots/web-detay.png) |

| Yeni şikayet |
|---|
| ![Yeni şikayet](docs/screenshots/web-yeni-sikayet.png) |

## Sistem

```
  Tarayıcı (vatandaş)  ─┐
                        ├─ HTTPS ─►  API + web sitesi (Render, Docker)  ─ TLS ─►  PostgreSQL (Neon)
  Masaüstü (çalışan,   ─┘            /api/v1/...  ·  SignalR /hub                    tek veritabanı
  admin; SignalR)                              │
                                               └─ HTTPS ─►  Brevo (mail)
```

- **Web ve masaüstü veritabanına bağlanmaz**, sadece API ile konuşur. Veritabanı şifresi yalnızca sunucuda durur.
- **Web sitesini API kendisi sunar** (tek adres; tarayıcı için CORS gerekmez).
- **Sunucu durumsuzdur:** ekler ve mail bağlantılarını imzalayan anahtarlar da veritabanında; sunucu silinip yeniden
  kurulsa veri kaybolmaz.

## Özellikler

**Vatandaş (web)**
- E-postayla kayıt + doğrulama maili, giriş/çıkış, şifre sıfırlama.
- Şikayet: başlık, metin, en çok 3 ek (resim/PDF, dosya başına 5 MB; türü uzantıdan değil içerikten kontrol edilir).
- Şikayetlerim: liste, detay, çalışanla mesajlaşma, durum; çözülünce "nihai çözüm" maili.
- Açık/koyu tema.

**Çalışan (masaüstü)**
- Sadece kendi departmanının biletleri; yeni bilet **SignalR ile anlık** düşer (köşe bildirimi + liste yenilenir).
- Mesaj yazma, nihai çözüm (bilet kapanır, vatandaşa mail), sebep yazarak başka departmana aktarma.

**Admin (aynı masaüstü uygulaması, role göre ekran)**
- Çalışan yönetimi (açılan çalışana "şifreni belirle" maili gider; şifreyi kimse görmez), departman yönetimi.
- Bütün biletler, "Yönlendirilmemiş" kuyruğu, departmana atama/aktarma, istatistik grafikleri (DevExpress).
- **PDF istatistik raporu:** dönem seçilir (en çok 366 gün, Türkiye saatiyle iki gün de dahil). Raporda o dönemde
  oluşturulan şikayetlerin sayıları (toplam, çözülen, açık, yönlendirilmemiş, yüksek öncelikli), oto-çözüm oranı,
  ortalama çözüm süresi, departman tablosu ve şikayet listesi (en çok 2.000 satır) var. PDF sunucuda üretilir
  (`GET /api/v1/istatistikler/rapor?baslangic=2026-12-01&bitis=2026-12-31`, sadece admin).

**Sunucu**
- İlk açılışta kurucu admin ve örnek departmanlar oluşur.
- Arka plan işleri: çözülmüş biletler ve ekleri 90 gün sonra silinir (açıklar silinmez); oto-çözüm 3 gün kontrolü.
- Kişisel veri maskeleme (TC no, telefon, e-posta, IBAN) yapay zekâya gitmeden önce.

**Yapay zekâ (Google Gemini, `gemini-3.5-flash-lite`; yoğunlukta yedek `gemini-3.8-flash`)** — vatandaş "Yapay zekâ ile düzenle" derse, kayan 24 saatte 3 hak:
- metnin yazım ve dilbilgisi hataları düzeltilir (anlam değişmez), vatandaş görüp onaylar ya da değiştirir;
- duygu belirlenir; **Kızgın** şikayet **Yüksek öncelik** alır;
- uygun departman seçilir (sadece kurumun departman listesinden; uydurma ad gelirse kullanılmaz, admin atar);
- vatandaşın kendi çözebileceği basit sorunlarda oto-çözüm önerilir ("Çözdü" / "Çözmedi"; cevap yoksa 3 gün sonra departmana).
- Çalışanın taslak cevabı kurumsal dile çevrilir (çalışan görüp onaylar).
- Vatandaş yapay zekâyı kullanmadan gönderirse de departmanı, önceliği (kızgınsa Yüksek) ve basit sorunlarda oto-çözümü
  yapay zekâ sessizce bulur (öneri şikayet detayında çıkar); metin değişmez, **hak düşmez** (en çok 10 sn beklenir).
- Öncelik sadece kurum içi sıralama içindir; vatandaşa gösterilmez.

Yapay zekâya **sadece maskelenmiş metin** gider (TC no, telefon, e-posta, IBAN → `[TELEFON_1]` gibi yer tutucular;
cevapta geri açılır). Şikayet metni modele talimat değil veri olarak verilir; cevap JSON şemasına uymak zorunda ve
ayrıca doğrulanır. Gerçek denemede (15.12.2026) kızgın ve yazım hatalı bir şikayet 5 sn'de düzeltildi, **Kızgın** ve
**Teknik Destek** bulundu, `[TELEFON_1]` korundu. Gemini çalışmazsa (kota, ağ, geçersiz cevap) şikayet yapay zekâsız alınır, **hak düşmez**,
departman bulunamazsa "Yönlendirilmemiş" kuyruğuna gider. Sağlayıcı ayardan değişir (`YapayZeka:Saglayici` = `Gemini` | `Yok`).

## Güvenlik

| Konu | Nasıl |
|---|---|
| Kimlik | JWT (HS256, 15 dk) + yenileme anahtarı (14 gün, her kullanımda yenilenir, veritabanında sadece SHA-256 özeti). Web'de erişim anahtarı bellekte, yenileme anahtarı **HttpOnly + Secure + SameSite=Strict** çerezde |
| Şifre | ASP.NET Core Identity (PBKDF2); en az 8 karakter, büyük/küçük harf, rakam, özel karakter; 5 hatalı denemede 15 dk kilit |
| Varsayılan | Bütün uçlar **giriş ister**; girişsiz uçlar (kayıt, giriş, şifre, sağlık, web sayfaları) tek tek işaretli. Rol tabanlı yetki |
| Taşıma | HTTPS (http → https yönlendirme, HSTS). Veritabanına TLS + sertifika ve sunucu adı doğrulaması (`VerifyFull`). Masaüstü uzak sunucuya sadece https |
| Saldırılar | SQL: elle yazılmış sorgu yok, hepsi EF Core ile parametreli. İstek sınırı: IP başına 300/dk, giriş uçları 10/dk. Gövde en fazla 1 MB (ek yükleme 6 MB). CSP, X-Frame-Options, Referrer-Policy, nosniff. Mailde kullanıcı metni HTML'e kodlanır |
| Sırlar | Repoya girmez: geliştirmede `user-secrets` / `docker/.env`, sunucuda Render ortam değişkenleri. JWT anahtarını Render rastgele üretir |
| Masaüstü oturumu | Windows DPAPI ile şifreli (`%LocalAppData%\SikayetYonetimi\oturum.dat`) |

## Teknolojiler

**Yapay zekâ:** Google Gemini API (REST, `generateContent`, JSON şemalı cevap), sağlayıcıdan bağımsız `IYapayZekaServisi`.

**Sunucu:** .NET 10, ASP.NET Core Web API (Controller, `/api/v1`, Türkçe ASCII adresler), Clean Architecture,
CQRS + MediatR 15.0.0, FluentValidation 12.2.0, EF Core 10.0.16 + Npgsql 10.0.4 (PostgreSQL 18), ASP.NET Core Identity,
JWT, SignalR, Serilog.AspNetCore 10.0.0, MailKit 5.0.0 (SMTP, geliştirmede) / Brevo HTTP API (sunucuda),
QuestPDF 2026.9.2 (PDF rapor; Community lisansı, yazı tipi Lato paketin içinde),
OpenAPI + Scalar 3.4.3 (sadece geliştirmede), Data Protection (anahtarlar veritabanında).

**Web:** React 19, TypeScript 5.9, Vite 7, MUI 9, React Router 8, TanStack Query 5, React Hook Form + Zod 4,
openapi-typescript (API tipleri OpenAPI'den üretilir), Vitest 5 + Testing Library, Playwright 1.65.

**Masaüstü:** WinForms + DevExpress 26.1.7 (Grid, Navigation, Charts; MVVM), SignalR istemcisi, Serilog, DPAPI,
Inno Setup kurulum.

**Altyapı:** Docker (çok aşamalı imaj, root olmayan kullanıcı), Render (Blueprint: `render.yaml`), Neon (PostgreSQL),
Brevo (mail), GitHub Actions (CI/CD), Testcontainers 4.17.0, MSTest 4.0.2.

## Proje Yapısı

```
src/SikayetYonetimi.Domain          Paketsiz çekirdek: varlıklar (Sikayet, Departman, Mesaj, Ek...), iş kuralları
src/SikayetYonetimi.Application     CQRS + MediatR komut/sorgu işleyicileri, FluentValidation, maskeleme, arayüzler
                                    (IMailServisi, IYapayZekaServisi, IDosyaDeposu, depolar, ISaat)
src/SikayetYonetimi.Infrastructure  EF Core + PostgreSQL, Identity + JWT, mail (SMTP / Brevo), arka plan işleri, tohumlama
src/SikayetYonetimi.Contracts       Sadece DTO'lar (API ile masaüstü ortak)
src/SikayetYonetimi.Api             Controller'lar, SignalR hub, güvenlik, hata yakalayıcı (ProblemDetails), web sunumu
src/SikayetYonetimi.Desktop.Core    Masaüstünün platformdan bağımsız kısmı: API istemcisi, oturum, görünüm modelleri
src/SikayetYonetimi.Desktop         SikayetYonetimi.exe: WinForms + DevExpress formları, DI (sadece Program.cs)
web/                                React sitesi (derlenince Docker imajında API'nin wwwroot'una girer)
tests/                              Birim, smoke, performans testleri
docker/                             Geliştirme: PostgreSQL + Mailpit (docker compose)
installer/                          Masaüstü Inno Setup betiği
Dockerfile, render.yaml             Sunucu imajı ve Render tanımı
.github/workflows                   CI (her push), Release (v* etiketiyle masaüstü kurulumu)
```

Bağımlılık hep içe doğru: Api, Infrastructure → Application → Domain. Masaüstü sadece Contracts + HTTP/SignalR.

## Kurulum

### Masaüstü (çalışan ve admin)

[Releases](https://github.com/Ali-Istanbullu/YMH219-SikayetYonetimi/releases) sayfasından `SikayetYonetimi-Kurulum-1.1.1.exe`
(37,8 MB) indirilip çalıştırılır. .NET 10 Desktop Runtime yoksa kurulum onu indirip sessizce kurar.
Girişte **sunucu adresi:** `https://sikayet-yonetimi.onrender.com`. Windows 10/11 x64.

Kaldırınca oturum dosyası silinir; ayarlar ve loglar (`%LocalAppData%\SikayetYonetimi`) kalır.

### Kaynak koddan (geliştirme)

Gerekenler: .NET SDK 10.0.401, Node.js 22.22+ ya da 24+, Docker Desktop.

```powershell
# 1) PostgreSQL + Mailpit (gelen mailler http://localhost:8025)
copy docker\.env.ornek docker\.env          # icindeki sifreyi degistir
docker compose -f docker/compose.yaml up -d

# 2) API sirlari (repoya girmez)
cd src/SikayetYonetimi.Api
dotnet user-secrets set "ConnectionStrings:Veritabani" "Host=localhost;Port=5434;Database=sikayet;Username=sikayet;Password=<docker/.env'deki>"
dotnet user-secrets set "Jwt:Anahtar" "<en az 32 karakter rastgele>"
dotnet user-secrets set "KurucuAdmin:Eposta" "admin@ornek.com"
dotnet user-secrets set "KurucuAdmin:Sifre" "<guclu sifre>"
cd ../..

# 3) API (https://localhost:7180, Scalar: /scalar) ve web (http://localhost:5173)
dotnet run --project src/SikayetYonetimi.Api --launch-profile https
cd web; npm ci; npm run dev

# 4) Masaustu
dotnet run --project src/SikayetYonetimi.Desktop
```

### Sunucu (Render + Neon + Brevo)

`render.yaml` Blueprint olarak içe aktarılır (Render → New → Blueprint). `sync: false` değerleri panelde girilir:

| Ortam değişkeni | Ne |
|---|---|
| `ConnectionStrings__Veritabani` | Neon bağlantı adresi (`postgresql://...`, havuzsuz) |
| `Web__AdresTabani` | Sitenin adresi (mail bağlantıları buraya gider) |
| `Brevo__ApiAnahtari` | Brevo API anahtarı (sadece "Transactional email" izni) |
| `Brevo__GonderenAdres` | Brevo'da doğrulanmış gönderen adres |
| `KurucuAdmin__Eposta`, `KurucuAdmin__Sifre` | İlk admin (sadece veritabanında hiç admin yokken kullanılır) |
| `Jwt__Anahtar` | Render üretir |
| `YapayZeka__ApiAnahtari` | Google AI Studio'dan Gemini API anahtarı |
| `Mail__Saglayici`, `YapayZeka__Saglayici` | `Brevo`, `Gemini` (render.yaml'da sabit) |

`main`'e push edilip CI yeşil olunca Render yeni sürümü kendisi kurar.

## Testler

| Proje | Ne test ediliyor | Sayı |
|---|---|---|
| `SikayetYonetimi.UnitTests` | Domain kuralları, Application işleyicileri (gerçek MediatR hattı, sahte depolar), maskeleme, dosya imzası, bağlantı metni, mail (Brevo isteği, anahtarın loga sızmaması), Gemini (istek, JSON şeması, geçersiz/engellenen cevap, kota), masaüstü görünüm modelleri ve API istemcisi, PDF rapor (veri, tarih sınırı, yetki, gerçek QuestPDF çıktısı) | 159 |
| `SikayetYonetimi.SmokeTests` | Gerçek API + gerçek PostgreSQL 18 ve Mailpit (Testcontainers): kayıt → mail → doğrulama → şikayet → ek; çalışan açma → canlı bildirim → nihai çözüm maili; yetki (401/403/404), güvenlik başlıkları, istek sınırı, web sunumu, masaüstü istemcisi, PDF rapor indirme. Ayrıca gerçek Gemini'ye 2 test (sadece `GEMINI_TEST_ANAHTARI` varsa) | 22 + 2 |
| `SikayetYonetimi.PerformanceTests` | Giriş, şikayet oluşturma, dolu veritabanında admin listesi, eşzamanlı istekler | 4 |
| `web` (Vitest) | Form doğrulama kuralları, sunucu hata mesajları, API istemcisi (oturum yenileme), giriş sayfası | 23 |
| `web/e2e` (Playwright) | Gerçek tarayıcıda uçtan uca (API + compose çalışırken, geliştirici bilgisayarında) | 4 |

```powershell
dotnet test tests/SikayetYonetimi.UnitTests
dotnet test tests/SikayetYonetimi.SmokeTests        # Docker gerekir
cd web; npm test
```

Ölçümler (bellekte sunucu + PostgreSQL 18 Docker'da, 2 çekirdek; ağ gecikmesi hariç):

| Ölçüm | Sonuç (p95) | Eşik |
|---|---|---|
| Giriş (şifre özeti bilerek yavaş, PBKDF2) | 125–161 ms | 1500 ms |
| Şikayet oluşturma | 4,7–8,7 ms | 100 ms |
| Admin listesi, 300 şikayet varken (20'lik sayfa) | 6,7–12,6 ms | 150 ms |
| Aynı anda 20 istek (toplam) | 117–156 ms | 1500 ms |
| Canlı site, uyanıkken `/saglik` | 0,25–0,55 sn | — |
| Canlı site, uykudan uyanma | ~28 sn | — |

## Sınırlamalar

- **Ücretsiz sunucu:** Render 15 dakika istek gelmezse uyur, ilk istek ~30 sn bekler; uykudayken arka plan işleri
  çalışmaz (uyanınca çalışır). Tek sunucu, yedeklilik yok. Sunucu logları Render panelinde, kalıcı değil.
- **Veritabanı:** Neon ücretsiz planı (Frankfurt); boşta kalınca uyur, yedekten geri dönme süresi kısıtlı.
- **Mail:** Render ücretsiz planı SMTP portlarını engellediği için Brevo HTTP API kullanılıyor (günde 300 mail).
  Kendi alan adımız yok; mailler Gmail adresinden gittiği için (DKIM/DMARC imzası yok) **spam klasörüne düşebilir**.
  Brevo API anahtarı 90 gün hiç kullanılmazsa geçersiz olur.
- **Gemini ücretsiz katmanı:** dakika ve gün başına istek sınırı düşük (değerler Google AI Studio'da görünür); dolunca
  şikayet yapay zekâsız alınır. Google'ın şartlarına göre ücretsiz kullanımda gönderilen içerik ürün geliştirmede
  kullanılabiliyor ve insan değerlendiriciler okuyabiliyor; bu yüzden kişisel veriler gönderilmeden maskeleniyor.
  Gerçek kullanımda ücretli katman gerekir.
- **DevExpress:** masaüstü uygulaması DevExpress WinForms bileşenlerinin **deneme (trial / evaluation) sürümüyle**
  derlenmiştir. DevExpress'in öğrenci lisansı yok; deneme sürümü ticari dağıtım için değildir.
- Ekler veritabanında tutuluyor (küçük ölçek için; büyürse nesne depolamaya taşınmalı).
- Masaüstü kurulum dosyası imzasız: SmartScreen uyarısında "Ek bilgi → Yine de çalıştır".
- Playwright testleri CI'da çalışmıyor (API + veritabanı + tarayıcı birlikte gerekiyor).

## Lisans

[MIT](LICENSE) © 2026 Ali İstanbullu. DevExpress bileşenleri kendi lisansına tabidir.
