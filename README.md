# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci Numarası:** B241210089
- **Adı Soyadı:** Fatıma Çakır
- **Ders Grubu:** 1. Öğretim B Grubu
- **GitHub Bağlantısı:** https://github.com/fatimacakir/VeterinerKlinigi.git

## Proje Hakkında
Bu proje, ASP.NET Core MVC (.NET 10) kullanılarak geliştirilen bir Veteriner Kliniği Randevu ve Hasta Takip Sistemidir. Uygulama üzerinden klinik hizmetleri, veteriner hekimlerin uzmanlık alanları ve müsaitlik saatleri, evcil hayvanların aşı ve muayene kayıtları ile randevu işlemleri yönetilebilmektedir. Sistem ayrıca yapay zekâ asistanlarının canlı klinik verilerini sorgulayıp işlem yapabilmesi için yetkilendirmeyle korunan bir **MCP (Model Context Protocol / JSON-RPC 2.0)** sunucusu ve **REST API** uçları içermektedir.

## Öne Çıkan Özellikler

- **Rol Bazlı Yetkilendirme (ASP.NET Core Identity):** `Admin`, `Veteriner` ve `Uye` rolleri ile her kullanıcıya özel erişim ve yönetim ekranları.
- **Evcil Hayvan ve Aşı Takibi:** Üyelerin birden fazla evcil hayvan kaydedebilmesi, aşı geçmişi ile yaklaşan aşı tarihlerinin takip edilmesi.
- **Akıllı Randevu Sistemi:** Seçilen hizmete göre o hizmeti verebilen aktif veteriner hekimlerin dinamik filtrelenmesi, çalışma saatleri ve hizmet süresiyle çakışma kontrolü, randevu onay/red ve muayene notu akışı.
- **Canlı Müsait Saat Seçimi (`/Randevu/Al`):** Hizmet, veteriner hekim ve tarih seçildiğinde REST API üzerinden güncel müsait saatlerin yüklenmesi ve tıklanabilir butonlarla seçilmesi.
- **Merkezi Servis Katmanı ve REST API:** `IKlinikServisi` üzerinden tek noktada iş mantığı; hizmetler, veterinerler, müsait saatler, randevular, yaklaşan aşılar ve klinik özeti için LINQ filtrelemeli DTO uç noktaları.
- **MCP Sunucusu (`JSON-RPC 2.0`):** `VeterinerKlinigi-MCP` sunucusu üzerinden `[Authorize]` korumalı, kullanıcı/rol izolasyonuna sahip **6 araç** (5 okuma + 1 veri yazan `randevu_olustur` aracı).
- **Yapay Zekâ Klinik Asistanı (`/Asistan`):** MCP araçlarını aynı servis katmanıyla çağırarak canlı verilerle yanıt veren asistan. `Gemini:ApiKey` tanımlandığında **Gemini API + MCP**, anahtar boş bırakıldığında ise **Yerel Akıllı Asistan + MCP** modunda çalışır.

## Teknoloji Yığını

- **Backend:** ASP.NET Core MVC (`.NET 10`), C#
- **Veritabanı:** SQLite (`veteriner.db`), Entity Framework Core (Code First, Migration) & LINQ
- **Kimlik Doğrulama:** ASP.NET Core Identity
- **Arayüz:** Razor Views, Bootstrap 5, HTML5, CSS3, JavaScript (`fetch` API), jQuery
- **Entegrasyon:** REST API (DTO + HTTP durum kodları), MCP (`JSON-RPC 2.0` özel sunucu uygulaması), Google Gemini API (isteğe bağlı)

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
│   ├── AppDbContext.cs     # EF Core & IdentityDbContext şema tanımları
│   └── SeedData.cs         # Roller, örnek kullanıcılar, hizmetler ve hekimler
├── DTOs/                   # API ve servis veri transfer nesneleri
├── Mcp/
│   ├── IKlinikMcpSunucusu.cs
│   ├── KlinikMcpSunucusu.cs # 6 araçlık JSON-RPC 2.0 MCP sunucusu
│   └── McpModelleri.cs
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
├── ekran-goruntuleri/      # Rapor ekran görüntüleri
├── appsettings.json
├── Program.cs
├── README.md
└── veteriner.db
```

## Veritabanı Modeli ve ER Diyagramı

Veritabanı katmanı `AppDbContext : IdentityDbContext<Kullanici>` sınıfı üzerinde Entity Framework Core (Code First) ile yönetilmektedir. ASP.NET Core Identity tablolarına (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles` vb.) ek olarak aşağıdaki 6 temel `DbSet` tablosu tanımlıdır:

- **`EvcilHayvanlar` (`EvcilHayvan`):** Hayvan sahiplerine ait evcil hayvan kayıtları.
- **`Veterinerler` (`Veteriner`):** Klinikte görev yapan veteriner hekimler, uzmanlık alanları ve çalışma saatleri.
- **`Hizmetler` (`Hizmet`):** Kliniğin sunduğu hizmetler, açıklama, ücret ve süre bilgileri.
- **`VeterinerHizmetler` (`VeterinerHizmet`):** `Veteriner` ve `Hizmet` arasındaki çoka-çok (`N-N`) ilişkiyi kuran ara tablo. Bileşik birincil anahtar **`(VeterinerId, HizmetId)`** olarak `OnModelCreating` içinde yapılandırılmıştır.
- **`Randevular` (`Randevu`):** Evcil hayvan, veteriner hekim ve hizmet eşleştirmeli randevu kayıtları, durum ve muayene notları.
- **`AsiKayitlari` (`AsiKaydi`):** Evcil hayvanlara ait geçmiş ve yaklaşan aşı takip kayıtları.

```mermaid
erDiagram
    Kullanici ||--o{ EvcilHayvan : "sahiptir"
    Kullanici |o..o{ Veteriner : "opsiyonel_hesap"
    EvcilHayvan ||--o{ AsiKaydi : "asi_gecmisi"
    EvcilHayvan ||--o{ Randevu : "randevu_alir"
    Veteriner ||--o{ Randevu : "sorumludur"
    Hizmet ||--o{ Randevu : "uygulanir"
    Veteriner ||--o{ VeterinerHizmet : "verir"
    Hizmet ||--o{ VeterinerHizmet : "sunulur"

    Kullanici {
        string Id PK
        string AdSoyad
        string UserName
        string Email
        string PhoneNumber
    }

    EvcilHayvan {
        int Id PK
        string Ad
        string Tur
        string Irk
        datetime DogumTarihi
        double Kilo
        string FotoUrl "nullable"
        string SahipId FK
    }

    Veteriner {
        int Id PK
        string AdSoyad
        string UzmanlikAlani
        timespan CalismaBaslangicSaati
        timespan CalismaBitisSaati
        bool AktifMi
        string KullaniciId "nullable"
    }

    Hizmet {
        int Id PK
        string Ad
        string Aciklama "nullable"
        decimal Ucret
        int SureDakika
    }

    VeterinerHizmet {
        int VeterinerId PK,FK
        int HizmetId PK,FK
    }

    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        datetime RandevuTarihi
        string SikayetVeNot "nullable"
        string MuayeneNotu "nullable"
        int Durum "RandevuDurumu enum"
    }

    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        datetime YapildigiTarih
        datetime SonrakiDozTarihi "nullable"
        string Notlar "nullable"
    }
```

> **`RandevuDurumu` enum değerleri:** `0 = Beklemede`, `1 = Onaylandi`, `2 = Reddedildi`, `3 = Tamamlandi`, `4 = IptalEdildi`.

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

Uygulama varsayılan olarak **`http://localhost:5154`** adresinde çalışır. İlk açılışta `Data/SeedData.cs` veritabanı migrasyonlarını uygular ve başlangıç verilerini (roller, hesaplar, hizmetler, veteriner hekimler ve hizmet eşleştirmeleri) otomatik olarak oluşturur. Depoda hazır `veteriner.db` dosyası da yer aldığından proje doğrudan örnek verilerle başlatılabilir.

### İsteğe Bağlı: Gemini API Anahtarı

`appsettings.json` içindeki `Gemini:ApiKey` alanı güvenlik amacıyla boş bırakılmıştır. Anahtar girmeden de asistan **Yerel Akıllı Asistan + MCP** modunda çalışır.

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

### Başlangıç Hizmetleri (`SeedData.cs`)

| Hizmet | Ücret | Süre |
| :--- | :--- | :--- |
| Genel Muayene | 600 TL | 30 dk |
| Karma Aşı Uygulaması | 850 TL | 20 dk |
| Kuduz Aşısı | 500 TL | 15 dk |
| Diş Taşı Temizliği | 1.800 TL | 45 dk |
| Cerrahi Operasyon / Kısırlaştırma | 3.500 TL | 90 dk |
| Tıraş ve Bakım | 750 TL | 40 dk |

> **Not:** Sıfır kurulumda `Data/SeedData.cs` yukarıdaki verileri oluşturur. Depoda yer alan hazır `veteriner.db` ise güncel demo kayıtlarını içerir (`Vet. Hek. Ahmet Yılmaz`, `Vet. Hek. Zeynep Kaya`, `Vet. Hek. Mehmet Demir`, `Vet.Hek.Gülşah Saygın`; 4 hizmet ve `Ateş` adlı köpek kaydı). Demo veritabanında `Ahmet Yılmaz` üzerinden `Kısırlaştırma Operasyonu` kaldırıldığı için `/Randevu/Al` ekranındaki dinamik hizmet filtresi doğrudan gözlemlenebilir.

## Temel Uygulama Sayfaları

| Sayfa | Yol | Erişim |
| :--- | :--- | :--- |
| Ana Sayfa | `/` | Herkes |
| AI Asistan | `/Asistan` | Herkes |
| Evcil Hayvan Ekle | `/EvcilHayvan/Ekle` | Giriş yapmış kullanıcı |
| Randevularım | `/Randevu` | Giriş yapmış kullanıcı |
| Randevu Al (Dinamik Saat Seçimi) | `/Randevu/Al` | Giriş yapmış kullanıcı |

## REST API Uç Noktaları

Tüm API uç noktaları doğrudan veritabanı entity sınıfları yerine **DTO** döndürür ve uygun HTTP durum kodlarını (`200`, `201`, `400`, `401`, `404`) kullanır.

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

### Örnek REST API İstek ve Cevabı

**İstek (`POST /api/randevular` — giriş yapmış `Uye` oturumu ile):**

```json
{
  "evcilHayvanId": 3,
  "veterinerId": 1,
  "hizmetId": 1,
  "tarih": "2026-12-20",
  "saat": "11:00",
  "sikayetVeNot": "Genel kontrol randevusu"
}
```

**Örnek Cevap (`201 Created` — DTO yapısı):**

```json
{
  "id": 4,
  "evcilHayvanId": 3,
  "evcilHayvanAdi": "Ateş",
  "evcilHayvanTuru": "Köpek",
  "sahipAdSoyad": "Mehmet Kaya",
  "veterinerId": 1,
  "veterinerAdSoyad": "Vet. Hek. Ahmet Yılmaz",
  "hizmetId": 1,
  "hizmetAdi": "Genel Muayene",
  "hizmetUcreti": 600.0,
  "sureDakika": 30,
  "randevuTarihi": "2026-12-20T11:00:00",
  "durum": "Beklemede",
  "sikayetVeNot": "Genel kontrol randevusu",
  "muayeneNotu": null
}
```

## MCP Sunucusu (`JSON-RPC 2.0`)

- **Sunucu Adı:** `VeterinerKlinigi-MCP`
- **Protokol:** `MCP / JSON-RPC 2.0` (`protocolVersion: "2024-11-05"`)
- **Araç Listesi (`GET`):** `http://localhost:5154/mcp/araclar`
- **JSON-RPC Uç Noktası (`POST`):** `http://localhost:5154/mcp`
- **Yetkilendirme:** `McpController` sınıfı `[Authorize]` özniteliğiyle korunmaktadır. Kimlik doğrulaması olmayan HTTP istekleri kabul edilmez; `kullaniciId`, `Admin` ve `Veteriner` bilgileri `KlinikMcpSunucusu` katmanına aktarılır.
- **Ortak Servis Katmanı:** Tüm MCP araçları, MVC sayfaları ve REST API ile aynı `IKlinikServisi` katmanını kullanır.

### Sunulan MCP Araçları (6 Araç)

| Araç Adı | Tür | Yetki / İzolasyon (`POST /mcp`) | Açıklama | Parametreler |
| :--- | :--- | :--- | :--- | :--- |
| `hizmetleri_listele` | Okuma | Giriş yapmış | Klinikte sunulan hizmetleri, sürelerini ve ücretlerini listeler | `arama` (string), `minUcret` (number), `maxUcret` (number) |
| `veterinerleri_listele` | Okuma | Giriş yapmış | Aktif veteriner hekimleri, uzmanlık alanlarını, çalışma saatlerini ve verdikleri hizmetleri listeler | `uzmanlik` (string), `hizmetId` (integer) |
| `musait_saatleri_getir` | Okuma | Giriş yapmış | Belirli bir veteriner hekim, hizmet ve tarih için uygun randevu saatlerini hesaplar | `veterinerId` (integer, varsayılan: `1`), `hizmetId` (integer, varsayılan: `1`), `tarih` (`yyyy-MM-dd`, varsayılan: yarın) |
| `yaklasan_asilari_getir` | Okuma | `Uye`: sadece kendi hayvanları; `Admin`/`Veteriner`: tümü | Belirtilen gün sayısı içinde yaklaşan aşı takvimi kayıtlarını listeler | `gunSayisi` (integer, varsayılan: `30`) |
| `klinik_ozeti_getir` | Okuma | `Admin`, `Veteriner` | Toplam randevu, aktif veteriner, hizmet, kayıtlı evcil hayvan ve yaklaşan aşı istatistiklerini döndürür | Parametresiz |
| `randevu_olustur` | **Yazma** | Giriş yapmış (sadece kendi evcil hayvanı veya `Admin`) | `'Beklemede'` durumunda yeni randevu oluşturur; çakışma, çalışma saati veya yetki sorunu varsa nedenini açıklar | `evcilHayvanId`*, `veterinerId`*, `hizmetId`*, `tarih`* (`yyyy-MM-dd`), `saat`* (`HH:mm`), `sikayetVeNot` |

### Örnek `tools/call` Testi (`randevu_olustur`)

`McpController` `[Authorize]` ile korunduğundan, test için önce tarayıcıda giriş yapıp (`uye@veteriner.com` / `sau`) Geliştirici Araçları (**F12 → Console**) üzerinden aşağıdaki istek gönderilir:

```javascript
fetch("/mcp", {
  method: "POST",
  headers: { "Content-Type": "application/json" },
  body: JSON.stringify({
    jsonrpc: "2.0",
    id: 1,
    method: "tools/call",
    params: {
      name: "randevu_olustur",
      arguments: {
        evcilHayvanId: 3,
        veterinerId: 1,
        hizmetId: 1,
        tarih: "2026-12-20",
        saat: "11:00",
        sikayetVeNot: "MCP test randevusu"
      }
    }
  })
}).then(r => r.json()).then(d => console.log(JSON.stringify(d, null, 2)));
```

**Canlı Test Sonucu (`isError: false`, `text` içeriği okunabilir JSON olarak):**

```json
{
  "mesaj": "Randevunuz başarıyla oluşturuldu.",
  "randevu": {
    "id": 4,
    "evcilHayvanId": 3,
    "evcilHayvanAdi": "Ateş",
    "evcilHayvanTuru": "Köpek",
    "sahipAdSoyad": "Mehmet Kaya",
    "veterinerId": 1,
    "veterinerAdSoyad": "Vet. Hek. Ahmet Yılmaz",
    "hizmetId": 1,
    "hizmetAdi": "Genel Muayene",
    "hizmetUcreti": 600.0,
    "sureDakika": 30,
    "randevuTarihi": "2026-12-20T11:00:00",
    "durum": "Beklemede",
    "sikayetVeNot": "MCP test randevusu",
    "muayeneNotu": null
  }
}
```

> **Yetki Kontrolü Doğrulaması:** Başka bir kullanıcıya ait veya mevcut olmayan `evcilHayvanId: 1` ile çağrıldığında araç `isError: true` ve `"Seçilen evcil hayvan bulunamadı veya bu işlem için yetkiniz yok."` mesajını döndürür.

## Ekran Görüntüleri

- **Ana Sayfa**  
  ![Ana Sayfa](ekran-goruntuleri/anasayfa.png)
- **Dinamik Randevu Alma ve Müsait Saat Seçimi (`/Randevu/Al`)**  
  ![Randevu Al](ekran-goruntuleri/randevu-al.png)
- **Klinik Yönetim Paneli (`Admin` Rolü ve MCP Test Randevusu)**  
  ![Klinik Yönetim Paneli](ekran-goruntuleri/admin-paneli.png)
- **AI Asistan — Veteriner Sorgusu (`veterinerleri_listele`)**  
  ![AI Asistan](ekran-goruntuleri/asistan.png)
- **AI Asistan — Müsait Saat Sorgusu (`musait_saatleri_getir`)**  
  ![AI Asistan Müsait Saatler](ekran-goruntuleri/asistan-saatler.png)
- **MCP Araç Listesi ve Yetkilendirme Bilgisi (`GET /mcp/araclar`)**  
  ![MCP Araç Listesi](ekran-goruntuleri/mcp-araclar.png)
- **MCP `randevu_olustur` Araç Çağrısı Testi (`POST /mcp`, `isError: false`)**  
  ![MCP Test](ekran-goruntuleri/mcp-test.png)
- **MCP `randevu_olustur` Çakışma Kontrolü (`isError: true`)**  
  ![MCP Çakışma Kontrolü](ekran-goruntuleri/mcp-cakisma.png)
## Lisans

Bu proje eğitim ve portföy amaçlı geliştirilmiştir. © 2026 - Fatıma Çakır