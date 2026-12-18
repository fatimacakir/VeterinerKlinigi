# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci Numarası:** B241210089
- **Adı Soyadı:** Fatıma Çakır
- **Ders Grubu:** 1. Öğretim B Grubu
- **GitHub Bağlantısı:** https://github.com/fatimacakir/VeterinerKlinigi.git

## Proje Hakkında
Bu proje, ASP.NET Core MVC (.NET 10) kullanılarak geliştirilen bir Veteriner Kliniği Randevu ve Hasta Takip Sistemidir. Uygulama üzerinden klinik hizmetleri, veteriner hekimlerin uzmanlık alanları ve müsaitlik saatleri, evcil hayvanların aşı ve muayene kayıtları ile randevu işlemleri yönetilebilmektedir. Sistem ayrıca yapay zekâ asistanlarının canlı klinik verilerini sorgulayabilmesi için MCP (Model Context Protocol / JSON-RPC 2.0) sunucusu ve REST API uçları içermektedir.

## Öne Çıkan Özellikler

- **Rol Bazlı Yetkilendirme (ASP.NET Core Identity):** `Admin`, `Veteriner` ve `Uye` rolleri ile her kullanıcıya özel erişim ve yönetim ekranları.
- **Evcil Hayvan ve Aşı Takibi:** Üyelerin evcil hayvan kaydı oluşturabilmesi, aşı takvimi ve yaklaşan aşı tarihlerinin takip edilmesi.
- **Akıllı Randevu Sistemi:** Seçilen hizmete göre o hizmeti verebilen aktif veteriner hekimlerin dinamik filtrelenmesi, çalışma saatleri ve hizmet süresiyle çakışma kontrolü.
- **Canlı Müsait Saat Seçimi (`/Randevu/Al`):** Hizmet, veteriner hekim ve tarih seçildiğinde REST API üzerinden güncel müsait saatlerin yüklenmesi ve tıklanabilir butonlarla seçilmesi.
- **Servis Katmanı ve REST API:** `IKlinikServisi` üzerinden merkezi iş mantığı; hizmetler, veterinerler, müsait saatler, randevular, yaklaşan aşılar ve klinik özeti için JSON uç noktaları.
- **MCP Sunucusu (`JSON-RPC 2.0`):** `VeterinerKlinigi-MCP` sunucusu üzerinden standart araç tanımları ve çağrılarıyla 5 farklı klinik sorgulama aracı.
- **Yapay Zekâ Klinik Asistanı (`/Asistan`):** MCP araçlarını kullanarak canlı verilerle yanıt veren asistan. `Gemini:ApiKey` tanımlandığında Gemini API ile, anahtar boş bırakıldığında ise yerel akıllı asistan + MCP modunda çalışır.

## Teknoloji Yığını

- **Backend:** ASP.NET Core MVC (`.NET 10`), C#
- **Veritabanı:** SQLite (`veteriner.db`) & Entity Framework Core
- **Kimlik Doğrulama:** ASP.NET Core Identity
- **Arayüz:** Razor Views, Bootstrap 5, jQuery, JavaScript (`fetch` API)
- **Entegrasyon:** REST API, MCP (`JSON-RPC 2.0`), Google Gemini API (isteğe bağlı)

## Proje Yapısı

```text
VeterinerKlinigi/
├── Controllers/
│   ├── Api/
│   │   ├── HizmetApiController.cs
│   │   ├── McpController.cs
│   │   ├── RandevuApiController.cs
│   │   └── VeterinerApiController.cs
│   ├── AsistanController.cs
│   └── RandevuController.cs
├── Data/
│   └── SeedData.cs         # Roller, örnek kullanıcılar, hizmetler ve hekimler
├── DTOs/                   # API ve servis veri transfer nesneleri
├── Mcp/                    # VeterinerKlinigi-MCP (JSON-RPC 2.0) sunucusu
├── Models/                 # Entity ve ViewModel sınıfları
├── Services/
│   ├── IKlinikServisi.cs
│   ├── KlinikServisi.cs
│   ├── IYapayZekaAsistanServisi.cs
│   └── YapayZekaAsistanServisi.cs
├── Views/
│   ├── Asistan/
│   ├── Randevu/
│   │   └── Al.cshtml
│   └── Shared/
│       └── _Layout.cshtml
├── appsettings.json
├── Program.cs
├── README.md
└── veteriner.db
```

## Kurulum ve Çalıştırma

### Gereksinimler

- .NET 10 SDK

### Adımlar

```bash
git clone [https://github.com/fatimacakir/VeterinerKlinigi.git](https://github.com/fatimacakir/VeterinerKlinigi.git)
cd VeterinerKlinigi
dotnet restore
dotnet build
dotnet run
```

Uygulama varsayılan olarak **`http://localhost:5154`** adresinde çalışır. İlk açılışta `Data/SeedData.cs` veritabanı migrasyonlarını uygular ve gerekli başlangıç verilerini (roller, hesaplar, hizmetler, veteriner hekimler ve hizmet eşleştirmeleri) otomatik olarak oluşturur. Depoda hazır `veteriner.db` dosyası da yer aldığından doğrudan örnek verilerle başlatılabilir.

### İsteğe Bağlı: Gemini API Anahtarı

`appsettings.json` içindeki `Gemini:ApiKey` alanı güvenlik amacıyla boş bırakılmıştır. Anahtar girmeden de asistan yerel akıllı asistan + MCP modunda çalışır.

```json
"Gemini": {
  "ApiKey": "",
  "Model": "gemini-2.5-flash"
}
```

Gerçek bir Gemini anahtarı kullanmak için anahtarı Git'e yüklemek yerine .NET User Secrets ile tanımlayabilirsiniz:

```bash
dotnet user-secrets set "Gemini:ApiKey" "API_ANAHTARINIZ"
```

## Varsayılan Test Hesapları

| Rol | Ad Soyad | E-posta | Şifre | Not |
| :--- | :--- | :--- | :--- | :--- |
| `Admin` | Klinik Yöneticisi | `b241210089@sakarya.edu.tr` | `sau` | Yönetim paneli erişimi |
| `Veteriner` | Vet. Hek. Ahmet Yılmaz | `ahmet@veteriner.com` | `sau` | Cerrahi ve Diş Sağlığı (`09:00–18:00`, tüm hizmetler) |
| `Veteriner` | Vet. Hek. Ayşe Demir | `ayse@veteriner.com` | `sau` | İç Hastalıkları, Aşı ve Koruyucu Hekimlik (`10:00–19:00`, cerrahi hariç) |
| `Uye` | Mehmet Kaya | `uye@veteriner.com` | `sau` | Örnek evcil hayvan sahibi |

### Başlangıç Hizmetleri

| Hizmet | Ücret | Süre |
| :--- | :--- | :--- |
| Genel Muayene | 600 TL | 30 dk |
| Karma Aşı Uygulaması | 850 TL | 20 dk |
| Kuduz Aşısı | 500 TL | 15 dk |
| Diş Taşı Temizliği | 1.800 TL | 45 dk |
| Cerrahi Operasyon / Kısırlaştırma | 3.500 TL | 90 dk |
| Tıraş ve Bakım | 750 TL | 40 dk |

> **Not:** Sıfır kurulumda `Data/SeedData.cs` yukarıdaki verileri oluşturur; depoda yer alan hazır `veteriner.db` ise güncel demo hekim ve hizmet eşleştirmelerini içerir.

## Temel Uygulama Sayfaları

| Sayfa | Yol | Erişim |
| :--- | :--- | :--- |
| Ana Sayfa | `/` | Herkes |
| AI Asistan | `/Asistan` | Herkes |
| Evcil Hayvan Ekle | `/EvcilHayvan/Ekle` | Giriş yapmış kullanıcı |
| Randevularım | `/Randevu` | Giriş yapmış kullanıcı |
| Randevu Al (Dinamik Saat Seçimi) | `/Randevu/Al` | Giriş yapmış kullanıcı |

## REST API Uç Noktaları

### Hizmetler (`/api/hizmetler`)

| Metot | Yol | Açıklama | Parametreler |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/hizmetler` | Hizmetleri listeler | `arama`, `minUcret`, `maxUcret` |
| `GET` | `/api/hizmetler/{id}` | Belirli bir hizmetin detayını getirir | `id` (route) |

### Veterinerler (`/api/veterinerler`)

| Metot | Yol | Açıklama | Parametreler |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/veterinerler` | Veteriner hekimleri listeler | `uzmanlik`, `hizmetId`, `sadeceAktif` (varsayılan: `true`) |
| `GET` | `/api/veterinerler/{id}` | Belirli bir veterinerin detayını getirir | `id` (route) |
| `GET` | `/api/veterinerler/{id}/musait-saatler` | Seçilen hizmet ve tarih için uygun randevu saatlerini döndürür | `id` (route), `hizmetId`, `tarih` (varsayılan: yarın) |

### Randevular (`/api/randevular`) — Kimlik Doğrulama Gerekli

| Metot | Yol | Yetki | Açıklama |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/randevular` | Giriş yapmış (`Admin`, `Veteriner`, `Uye`) | Role göre randevuları listeler (`baslangic`, `bitis`, `durum`, `veterinerId`) |
| `POST` | `/api/randevular` | Giriş yapmış | Yeni randevu oluşturur (`evcilHayvanId`, `veterinerId`, `hizmetId`, `tarih`, `saat`, `sikayetVeNot`) |
| `PUT` | `/api/randevular/{id}/iptal` | Giriş yapmış | Beklemedeki randevuyu iptal eder |
| `GET` | `/api/randevular/yaklasan-asilar` | Giriş yapmış | Yaklaşan aşı kayıtlarını listeler (`gun`, varsayılan: `30`) |
| `GET` | `/api/randevular/ozet` | `Admin`, `Veteriner` | Klinik özet istatistiklerini döndürür |

## MCP Sunucusu (`JSON-RPC 2.0`)

- **Sunucu Adı:** `VeterinerKlinigi-MCP`
- **Protokol:** `MCP / JSON-RPC 2.0`
- **Araç Listesi (`GET`):** `http://localhost:5154/mcp/araclar`
- **JSON-RPC Uç Noktası (`POST`):** `http://localhost:5154/mcp`

### Sunulan MCP Araçları

| Araç Adı | Açıklama | Parametreler |
| :--- | :--- | :--- |
| `hizmetleri_listele` | Klinikte sunulan veteriner hizmetlerini, sürelerini ve ücretlerini listeler | `arama` (string), `minUcret` (number), `maxUcret` (number) |
| `veterinerleri_listele` | Aktif veteriner hekimleri, uzmanlık alanlarını, çalışma saatlerini ve verdikleri hizmetleri listeler | `uzmanlik` (string), `hizmetId` (integer) |
| `musait_saatleri_getir` | Belirli bir veteriner hekim, hizmet ve tarih için uygun randevu saatlerini hesaplar | `veterinerId` (integer, varsayılan: `1`), `hizmetId` (integer, varsayılan: `1`), `tarih` (`yyyy-MM-dd`, varsayılan: yarın) |
| `yaklasan_asilari_getir` | Belirtilen gün sayısı içinde yaklaşan aşı takvimi kayıtlarını listeler | `gunSayisi` (integer, varsayılan: `30`) |
| `klinik_ozeti_getir` | Toplam randevu, aktif veteriner, hizmet, kayıtlı evcil hayvan ve yaklaşan aşı istatistiklerini döndürür | Parametresiz |

### Örnek `tools/call` İsteği

**JSON Gövdesi (`POST http://localhost:5154/mcp`):**

```json
{
  "jsonrpc": "2.0",
  "id": 1,
  "method": "tools/call",
  "params": {
    "name": "klinik_ozeti_getir"
  }
}
```

**PowerShell ile Test:**

```powershell
Invoke-RestMethod -Uri "http://localhost:5154/mcp" -Method Post -ContentType "application/json" -Body '{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"klinik_ozeti_getir"}}' | ConvertTo-Json -Depth 6
```

## Lisans

Bu proje eğitim ve portföy amaçlı geliştirilmiştir. © 2026 - Fatıma Çakır