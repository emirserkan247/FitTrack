# FitTrack — Bilimsel Fitness & Beslenme Takip Uygulaması

**FitTrack**, ASP.NET Core 8 (.NET 8) ve Clean Architecture prensipleriyle sıfırdan geliştirilmiş; **%100 ücretsiz (0 TL / kredi kartsız)** bulut altyapısı ve açık API'ler üzerinde çalışan, yapay zeka destekli tam yığın (Full-Stack) bir fitness, beslenme ve antrenman takip platformudur.

---

## Öne Çıkan Özellikler

- **Bilimsel Beslenme & Makro Motoru (C# Service):**
  - **Mifflin-St Jeor** formülüyle BMR (Bazal Metabolizma Hızı) ve aktivite çarpanıyla TDEE (Günlük Toplam Enerji Harcaması) hesaplar.
  - Hedefe göre (**Yağ Yakımı** `-%20`, **Kas Kazanımı** `+%10`, **Güç Artışı** `+%5`, **Form Koruma** `%0`) güvenli kalori tabanları ve bilimsel protein (`g/kg`), yağ (`≥ 0.6 g/kg`) ve karbonhidrat hedefleri belirler.
  - 3 farklı makro stili (*Dengeli*, *Yüksek Protein / Düşük Karbonhidrat*, *Performans*) ve 3–5 öğünlük canlı dağılım önerisi sunar.
- **Hibrit & Bilimsel Antrenman Üreticisi (Rules + wger + Gemini AI):**
  - Haftalık antrenman gün sayısına (2–6 gün) göre split yapısını (*Full Body*, *Upper/Lower*, *Push/Pull/Legs + Upper/Lower*, *PPL ×2*) ve hedefe göre set, tekrar, dinlenme aralıklarını deterministik C# kurallarıyla oluşturur.
  - **wger API** üzerinden filtrelenmiş İngilizce egzersiz havuzunu çeker (24 saat önbellekli); **Google Gemini (`gemini-3.6-flash` + otomatik yedek zinciri)** ile egzersizleri seçip her hareket için doğal Türkçe teknik ipucu ekler.
  - Egzersiz adları fitness literatüründeki orijinal İngilizce biçiminde (*Squat*, *Bench Press*, *Romanian Deadlift*, *Lat Pulldown* vb.) korunur.
- **Canlı Otomatik Tamamlama (Autocomplete) & Yazım Toleranslı Besin Arama:**
  - 2. karakterden itibaren `350 ms` debounce ile açılan canlı öneri listesi.
  - Türkçe karakter duyarsızlığı (`ı/i`, `ş/s`, `ğ/g`, `ü/u`, `ö/o`, `ç/c`) ve **Damerau-Levenshtein** yazım hatası toleransı (*"fılız"* yazılsa bile *Filiz* ürünlerini getirir).
  - 65+ kalemlik yerel Türk yemekleri/market ürünleri kataloğu ile **Open Food Facts** (`search.openfoodfacts.org`) canlı internet araması hibrit çalışır; 100g değerleri otomatik dolar ve girilen gramaja göre oranlanır.
- **Fotoğraftan AI Kalori Analizi (Gemini Vision):**
  - Yüklenen yemek fotoğrafını (`IFormFile`) yapılandırılmış JSON şemasıyla analiz eder; öğe bazlı tahmini gramaj, kalori, protein/karbonhidrat/yağ ve güven skorunu döndürür.
  - Kullanıcı önizleme ekranında gramajları düzenleyip öğeleri onaylayarak ikinci kez AI kotası harcamadan günlüğüne kaydedebilir.
- **Günlük Beslenme Takibi & 7 Günlük Uyum Grafiği:**
  - Alınan / hedef / kalan kalori halkası, makro ilerleme çubukları, öğün bazlı kırılım (*Kahvaltı, Öğle, Akşam, Ara Öğün*) ve geçmiş/gelecek günler arasında hızlı geçiş.
- **Mobil Uyumlu Karanlık / Aydınlık Tema & PWA:**
  - Varsayılan **Karanlık Tema (Dark Mode)** ve `localStorage` kalıcılıklı tek tık **Aydınlık Tema (Light Mode)** geçişi.
  - `manifest.json` ve mobil meta etiketleri sayesinde telefondan **"Ana Ekrana Ekle"** ile tam ekran mobil uygulama gibi çalışır.

---

## Mimari (Clean Architecture)

Proje, bağımlılık yönünün dıştan içe (`API → Infrastructure → Application → Core`) aktığı 4 katmanlı temiz mimariyle yapılandırılmıştır:

```text
FitTrack/
├── Dockerfile                        # Multi-stage .NET 8 SDK -> ASP.NET Runtime (non-root)
├── .dockerignore                     # Gizli dosyalar ve build çıktıları hariç
├── FitTrack.sln
└── src/
    ├── FitTrack.Core/                # Domain Entity'leri ve Enum'lar (sıfır dış bağımlılık)
    ├── FitTrack.Application/         # DTO'lar, Servis Arayüzleri, Nutrition & Workout motorları
    ├── FitTrack.Infrastructure/      # EF Core + Npgsql (PostgreSQL), Migrations, wger/OFF/Gemini client'ları
    └── FitTrack.API/                 # Controller'lar, JWT Auth, Rate Limiting, Middleware
        └── wwwroot/                  # Tek sunucudan servis edilen responsive Vanilla JS/CSS PWA arayüzü
```

---

## Teknoloji Yığını (%100 Ücretsiz Altyapı)

| Katman | Teknoloji / Servis |
|---|---|
| **Backend** | ASP.NET Core 8 Web API, C# 12 |
| **ORM & Veritabanı** | Entity Framework Core 8, Npgsql, **Neon PostgreSQL** (Free Tier) |
| **Kimlik Doğrulama** | JWT Bearer (HS256), **BCrypt.Net-Next** (Work Factor 11) |
| **Yapay Zeka (Vision & LLM)** | **Google AI Studio — Gemini API** (`gemini-3.6-flash` → `gemini-3.5-flash` → `gemini-3.5-flash-lite` otomatik fallback) |
| **Besin & Egzersiz API'leri** | **Open Food Facts** (Search-a-licious) + Yerel TR Kataloğu, **wger API v2** |
| **Frontend** | Vanilla ES6+ JavaScript, Modern CSS Variables (Dark/Light), PWA (`manifest.json`) |
| **Konteyner & Hosting** | Multi-stage **Docker**, **Render** Free Web Service |

---

## Güvenlik Mimarisi

- **Yetkilendirme & IDOR Koruması:** Tüm profil, beslenme, antrenman ve günlük uçları `[Authorize]` ile korunur; `UserId` asla route/query/body'den alınmaz, yalnızca doğrulanmış JWT claim'lerinden okunur. `JwtBearerEvents.OnTokenValidated` aşamasında kullanıcının veritabanında hâlâ var olduğu doğrulanır.
- **Timing-Attack Koruması:** Giriş sırasında e-posta kayıtlı olmasa bile sabit sahte BCrypt özeti doğrulanarak kullanıcı numaralandırma (user enumeration) engellenir.
- **API Kotası & Rate Limiting (`ASP.NET Core RateLimiter`):**
  - AI Fotoğraf Analizi: Kullanıcı başına **günde maks. 10 istek** (`429 Too Many Requests` + Türkçe uyarı).
  - AI Antrenman Üretimi (`useAi=true`): Kullanıcı başına **günde maks. 5 istek** (`useAi=false` kural tabanlı üretim sınırsızdır).
  - Kimlik Doğrulama (`/api/auth/*`): IP başına dakikada maks. 15 istek (brute-force koruması) + genel flood sınırı (`120/dk`).
  - Reverse proxy (`Render`) arkasında gerçek istemci IP'si ve HTTPS tespiti için `UseForwardedHeaders()` yapılandırılmıştır.
- **XSS, Dosya Yükleme & Üretim Korumaları:**
  - `Content-Security-Policy` (`script-src 'self'; frame-ancestors 'none'`), `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY` ve Production ortamında `HSTS`.
  - Fotoğraf yüklemelerinde istemci `Content-Type` başlığına güvenilmez; dosya imzası (**magic bytes**: `JPEG / PNG / WEBP`) ve `5 MB` boyut sınırı kontrol edilir.
  - Swagger UI yalnızca `Development` ortamında aktiftir; `Production` ortamında tamamen kapalıdır. Beklenmeyen hatalarda dışarıya stack trace sızdırılmaz.

---

## Temel API Uçları

| Grup | Uçlar |
|---|---|
| **Auth** | `POST /api/auth/register`, `POST /api/auth/login` |
| **Profil & Beslenme** | `GET /api/profile`, `PUT /api/profile`, `GET /api/nutrition/plan`, `POST /api/nutrition/recalculate` |
| **Besin & Vision AI** | `GET /api/food/search`, `GET /api/food/barcode/{barcode}`, `POST /api/food/analyze-photo` |
| **Günlük Kayıt** | `GET /api/log`, `GET /api/log/summary`, `POST /api/log/entries/product`, `POST /api/log/entries/manual`, `POST /api/log/entries/photo-confirm`, `DELETE /api/log/entries/{id}` |
| **Antrenman** | `POST /api/workout/generate?useAi=true\|false`, `GET /api/workout/plan` |
| **Sağlık** | `GET /health` |

---

## Yerel Ortamda Kurulum

### Gereksinimler
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- `dotnet-ef` aracı: `dotnet tool install --global dotnet-ef --version 8.0.11`
- Ücretsiz bir [Neon PostgreSQL](https://neon.tech) veritabanı ve [Google AI Studio](https://aistudio.google.com/apikey) API anahtarı

### 1. Depoyu Klonla ve Yapılandır
```bash
git clone https://github.com/emirserkan247/FitTrack.git
cd FitTrack
```

`src/FitTrack.API/appsettings.Development.json` dosyasını oluşturup kendi ücretsiz anahtarlarınızla doldurun (bu dosya `.gitignore` içindedir, repoya gönderilmez):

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

### 2. Veritabanı Migration'larını Uygula ve Çalıştır
```bash
dotnet ef database update -p src/FitTrack.Infrastructure -s src/FitTrack.API
dotnet run --project src/FitTrack.API
```

- **Web Arayüzü:** `http://localhost:5286`
- **Swagger UI (yalnızca Development):** `http://localhost:5286/swagger`
- **Sağlık Kontrolü:** `http://localhost:5286/health`

---

## Docker ve Render ile Ücretsiz Canlıya Alma

### Docker ile Yerel Test
```bash
docker build -t fittrack .
docker run -p 8080:8080 \
  -e ConnectionStrings__DefaultConnection="<NEON_CONNECTION_STRING>" \
  -e Jwt__Secret="<EN_AZ_32_KARAKTERLIK_SECRET>" \
  -e Gemini__ApiKey="<GEMINI_API_KEY>" \
  fittrack
```

### Render (Free Web Service)
1. [Render](https://render.com) üzerinde **New → Web Service** seçip bu GitHub reposunu bağlayın.
2. **Runtime:** `Docker` · **Plan:** `Free` · **Health Check Path:** `/health`.
3. **Environment** sekmesinde şu değişkenleri tanımlayın:
   - `ConnectionStrings__DefaultConnection`
   - `Jwt__Secret` *(en az 32 karakter)*
   - `Gemini__ApiKey`
   - `OpenFoodFacts__UserAgent` *(opsiyonel)*
4. Deploy tamamlandığında uygulama HTTPS üzerinden canlıya geçer; mobilde tarayıcı menüsünden **Ana Ekrana Ekle** diyerek PWA olarak kullanabilirsiniz.
