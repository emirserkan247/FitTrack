# FitTrack — Bilimsel Fitness & Beslenme Takip Uygulaması

[![Canlı Uygulama](https://img.shields.io/badge/Canlı%20Uygulama-FitTrack%20Web%20App-10b981?style=for-the-badge)](https://fittrack-wwim.onrender.com)

👉 **Hemen Deneyin (Live Demo):** https://fittrack-wwim.onrender.com

---

## FitTrack Nedir? Nasıl Kullanılır?

**FitTrack**, günlük kalori ve makro takibinizi bilimsel formüllerle kolaylaştıran, tabak fotoğrafından yapay zeka ile kalori hesaplayabilen ve hedefinize özel haftalık antrenman programı üreten ücretsiz bir web & mobil (PWA) uygulamasıdır.

1. **Kayıt Olun & Profilinizi Tamamlayın:** E-posta adresinizle ücretsiz hesap oluşturun; cinsiyet, yaş, boy, kilo, aktivite seviyesi, hedef (*Yağ Yakımı, Kas Kazanımı, Güç Artışı, Form Koruma*) ve haftalık antrenman gününüzü girin. Günlük kalori, protein, karbonhidrat ve yağ hedefleriniz anında hesaplanır.
2. **Besinlerinizi Saniyeler İçinde Ekleyin:** Arama kutusuna yazmaya başladığınız anda Türkiye market ürünleri (*Filiz makarna, Pınar süt, Sütaş yoğurt* vb.) ve yaygın Türk yemekleri arasından öneriler açılır; yalnızca gramajı girip öğüne eklersiniz.
3. **Tabak Fotoğrafından Kalori Hesaplayın:** Yemeğinizin fotoğrafını yükleyin; yapay zeka tabaktaki yemekleri, tahmini gramajları ve makroları çıkarsın, isterseniz gramajları düzenleyip tek tıkla günlüğünüze kaydedin.
4. **Kişiye Özel Antrenman Programı Oluşturun:** Haftalık antrenman gün sayınıza ve hedefinize uygun bilimsel split, set, tekrar, dinlenme süreleri ve Türkçe teknik ipuçlarıyla programınızı tek tıkla üretin ve istediğiniz zaman yenileyin.

> **📱 Mobil Uygulama Gibi Kullanın:** Telefon tarayıcınızdan https://fittrack-wwim.onrender.com adresini açıp tarayıcı menüsünden **"Ana Ekrana Ekle" (Add to Home Screen)** seçeneğini seçerek FitTrack'i tam ekran bir mobil uygulama (PWA) gibi kullanabilirsiniz.
>
> **⏳ İlk Açılış Notu:** Uygulama %100 ücretsiz bulut sunucusu (Render Free Tier) üzerinde barındırılmaktadır. Sunucu uzun süre kullanılmadığında uyku moduna geçtiği için ilk açılış yaklaşık **30–40 saniye** sürebilir; sonrasında tüm sayfalar hızla çalışır.

---

## Öne Çıkan Özellikler

- **Bilimsel BMR / TDEE ve Makro Hedefleme:** **Mifflin-St Jeor** formülüyle bazal metabolizma hızı (BMR) ve aktivite çarpanıyla günlük enerji harcaması (TDEE) hesaplanır. Hedefe göre güvenli kalori açığı/fazlası, bilimsel protein/yağ/karbonhidrat hedefleri, 3 farklı makro stili (*Dengeli, Yüksek Protein, Performans*) ve 3–5 öğün dağılımı sunulur.
- **Canlı Otomatik Tamamlama & Akıllı Besin Arama:** 2. karakterden itibaren `350 ms` debounce ile açılan canlı öneri listesi; Türkçe karakter duyarsızlığı (`ı/i`, `ş/s`, `ğ/g`, `ü/u`, `ö/o`, `ç/c`) ve yazım hatası toleransı (*"fılız"* yazılsa bile *Filiz* sonuçlarını getirir). Yerel Türk mutfağı/market kataloğu ile **Open Food Facts** canlı internet araması hibrit çalışır.
- **Fotoğraftan AI Kalori Analizi (Gemini Vision):** Yüklenen yemek fotoğrafını yapılandırılmış JSON çıktısıyla analiz ederek yemek adlarını, tahmini gramajları, kalori/makro değerlerini ve güven skorlarını önizleme ekranında sunar; kullanıcı onayladığında günlüğe kaydeder.
- **Hibrit & Bilimsel Antrenman Üreticisi (Rules + wger + AI):** Haftalık gün sayısına (2–6 gün) göre *Full Body*, *Upper/Lower* veya *Push/Pull/Legs* iskeleti ile set/tekrar/dinlenme kuralları deterministik olarak belirlenir; **wger API** ve **Google Gemini** ile orijinal İngilizce literatür adlarıyla (*Squat, Bench Press, Romanian Deadlift, Lat Pulldown* vb.) ve Türkçe teknik ipuçlarıyla program oluşturulur.
- **Günlük Takip, 7 Günlük Özet & Karanlık/Aydınlık Tema:** Kalori halkası, makro ilerleme çubukları, öğün bazlı dağılım, geçmiş/gelecek gün geçişi ve `localStorage` kalıcılıklı Karanlık (varsayılan) / Aydınlık tema desteği.

---

## Geliştirici & Teknik Mimari Detayları

### Teknoloji Yığını (%100 Ücretsiz Altyapı)

| Katman | Teknoloji / Servis |
|---|---|
| **Backend** | C# 12, ASP.NET Core 8 Web API |
| **ORM & Veritabanı** | Entity Framework Core 8, Npgsql, **Neon PostgreSQL** (Free Tier) |
| **Kimlik Doğrulama** | JWT Bearer (HS256), **BCrypt.Net-Next** (Work Factor 11) |
| **Yapay Zeka (Vision & LLM)** | **Google AI Studio — Gemini API** (`gemini-3.6-flash` → `gemini-3.5-flash` → `gemini-3.5-flash-lite` otomatik fallback) |
| **Dış Veri API'leri** | **Open Food Facts** (Search-a-licious) + Yerel TR Kataloğu, **wger API v2** |
| **Frontend** | Vanilla ES6+ JavaScript, Modern CSS Variables (Dark/Light), PWA (`manifest.json`) |
| **Konteyner & Barındırma** | Multi-stage **Docker**, **Render** Free Web Service |

### Clean Architecture Katman Yapısı

Bağımlılıklar dıştan içe (`API → Infrastructure → Application → Core`) akacak şekilde 4 katmanda ayrıştırılmıştır:

```text
FitTrack/
├── Dockerfile                        # Multi-stage .NET 8 SDK -> ASP.NET Runtime (non-root)
├── .dockerignore                     # Gizli dosyalar ve derleme çıktıları hariç
├── FitTrack.sln
└── src/
    ├── FitTrack.Core/                # Domain Entity'leri ve Enum'lar (sıfır dış bağımlılık)
    ├── FitTrack.Application/         # DTO'lar, Servis Arayüzleri, Nutrition & Workout kuralları
    ├── FitTrack.Infrastructure/      # EF Core + Npgsql, Migrations, wger/OFF/Gemini istemcileri
    └── FitTrack.API/                 # Controller'lar, JWT Auth, Rate Limiting, Middleware
        └── wwwroot/                  # Tek sunucudan sunulan responsive Vanilla JS/CSS PWA arayüzü
```

### Güvenlik Mimarisi

- **JWT & IDOR Koruması:** Tüm kullanıcı verisi ve AI uçları `[Authorize]` ile korunur; `UserId` yalnızca doğrulanmış JWT claim'lerinden okunur ve `JwtBearerEvents.OnTokenValidated` aşamasında kullanıcının veritabanında var olduğu teyit edilir.
- **Timing-Attack Koruması:** Giriş denemelerinde e-posta kayıtlı olmasa bile sabit sahte BCrypt özeti doğrulanarak zamanlama farkıyla kullanıcı tespiti önlenir.
- **API Kotası & Rate Limiting (`ASP.NET Core RateLimiter`):**
  - AI Fotoğraf Analizi: Kullanıcı başına **günde maks. 10 istek** (`429 Too Many Requests`).
  - AI Antrenman Üretimi (`useAi=true`): Kullanıcı başına **günde maks. 5 istek** (`useAi=false` kural tabanlı üretim sınırsızdır).
  - Kimlik Doğrulama (`/api/auth/*`): IP başına dakikada maks. 15 istek + genel flood koruması (`120/dk`).
  - Reverse proxy arkasında gerçek istemci IP'si ve HTTPS şeması için `UseForwardedHeaders()` ve Production'da `UseHsts()` aktiftir.
- **XSS, Dosya Yükleme & Üretim Korumaları:** Sıkı `Content-Security-Policy` (`script-src 'self'; frame-ancestors 'none'`), `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`; fotoğraf yüklemede magic-byte (`JPEG/PNG/WEBP`) ve `5 MB` sınırı; Swagger UI yalnızca `Development` ortamında açıktır (`Production`'da kapalı).

### Temel API Uçları

| Grup | Uçlar |
|---|---|
| **Auth** | `POST /api/auth/register`, `POST /api/auth/login` |
| **Profil & Beslenme** | `GET /api/profile`, `PUT /api/profile`, `GET /api/nutrition/plan`, `POST /api/nutrition/recalculate` |
| **Besin & Vision AI** | `GET /api/food/search`, `GET /api/food/barcode/{barcode}`, `POST /api/food/analyze-photo` |
| **Günlük Kayıt** | `GET /api/log`, `GET /api/log/summary`, `POST /api/log/entries/product`, `POST /api/log/entries/manual`, `POST /api/log/entries/photo-confirm`, `DELETE /api/log/entries/{id}` |
| **Antrenman** | `POST /api/workout/generate?useAi=true\|false`, `GET /api/workout/plan` |
| **Sağlık** | `GET /health` |

---

## Yerel Kurulum ve Docker ile Çalıştırma

### Gereksinimler
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) ve `dotnet-ef` (`dotnet tool install --global dotnet-ef --version 8.0.11`)
- Ücretsiz [Neon PostgreSQL](https://neon.tech) veritabanı ve [Google AI Studio](https://aistudio.google.com/apikey) API anahtarı

### Yerel Geliştirme
```bash
git clone https://github.com/emirserkan247/FitTrack.git
cd FitTrack
```

`src/FitTrack.API/appsettings.Development.json` dosyasını oluşturup kendi anahtarlarınızla doldurun (`.gitignore` kapsamında repoya gönderilmez):

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=<NEON_HOST>.neon.tech;Port=5432;Database=neondb;Username=<NEON_USER>;Password=<NEON_PASSWORD>;SSL Mode=Require;Trust Server Certificate=true"
  },
  "Jwt": {
    "Issuer": "FitTrack.API",
    "Audience": "FitTrack.Client",
    "Secret": "<EN_AZ_32_KARAKTERLIK_RASTGELE_GIZLI_ANAHTAR>",
    "ExpiryMinutes": 120
  },
  "Gemini": {
    "ApiKey": "<GOOGLE_AI_STUDIO_API_KEY>",
    "Model": "gemini-3.6-flash",
    "FallbackModels": [ "gemini-3.5-flash", "gemini-3.5-flash-lite" ],
    "BaseUrl": "https://generativelanguage.googleapis.com/v1beta"
  },
  "OpenFoodFacts": {
    "SearchBaseUrl": "https://search.openfoodfacts.org",
    "UserAgent": "FitTrack/1.0 (<EMAIL_ADRESINIZ>)"
  },
  "Wger": {
    "BaseUrl": "https://wger.de/api/v2"
  }
}
```

```bash
dotnet ef database update -p src/FitTrack.Infrastructure -s src/FitTrack.API
dotnet run --project src/FitTrack.API
```

### Docker ile Çalıştırma
```bash
docker build -t fittrack .
docker run -p 8080:8080 \
  -e ConnectionStrings__DefaultConnection="<NEON_CONNECTION_STRING>" \
  -e Jwt__Secret="<EN_AZ_32_KARAKTERLIK_SECRET>" \
  -e Gemini__ApiKey="<GEMINI_API_KEY>" \
  fittrack
```
