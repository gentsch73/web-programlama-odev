# VetKlinik – Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Öğrenci No** | B241210384 |
| **Ad Soyad** | Berkay Genç |
| **Ders Grubu** | _(doldurulacak)_ |
| **GitHub** | https://github.com/gentsch73/web-programlama-odev |

Sakarya Üniversitesi · Web Programlama · 2026-2027 Güz dönemi proje ödevi.

## Proje Hakkında

Tek bir veteriner kliniği için randevu ve hasta takip sistemi:

- Klinik, çalışma saatlerini ve verdiği hizmetleri (süre + ücret) tanımlar.
- Veteriner hekimlerin uzmanlık alanları, verebildiği hizmetler ve haftalık müsaitlik saatleri tutulur.
- Üyeler kayıt olur ve birden fazla evcil hayvan ekler (tür, ırk, doğum tarihi, kilo, fotoğraf). Her hayvanın aşı kayıtları tutulur.
- Üye hayvanı, hizmeti ve hekimi seçerek randevu alır. Sistem hekimin müsaitliğine ve mevcut randevulara bakarak çakışmayı engeller. Randevu önce **Bekliyor** durumundadır; admin veya hekim onaylar/reddeder.
- Hekim tamamlanan randevuya muayene notu yazar.
- REST API (DTO + LINQ raporları) ve yapay zekâ istemcileri için MCP sunucusu aynı servis katmanını kullanır.

## Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10), C#
- Entity Framework Core 10 (Code First + Migration), SQLite, LINQ
- ASP.NET Core Identity (roller: Admin, Veteriner, Uye)
- ModelContextProtocol.AspNetCore (MCP sunucusu)
- Bootstrap 5, jQuery, jQuery Validation

## Çalıştırma

Gereksinim: .NET 10 SDK.

```bash
git clone https://github.com/gentsch73/web-programlama-odev.git
cd web-programlama-odev
dotnet tool restore   # dotnet-ef aracını kurar
dotnet run
```

Veritabanı (`vetklinik.db`) ilk çalıştırmada migration'larla otomatik oluşur ve başlangıç verisi yüklenir.

**Admin girişi:** `b241210384@sakarya.edu.tr` / `sau`

Yeni kullanıcılar **Kayıt Ol** sayfasından kaydolur ve otomatik olarak `Uye` rolünü alır.

## Veritabanı (ER Diyagramı)

```mermaid
erDiagram
    Kullanici ||--o{ EvcilHayvan : "sahibidir"
    Kullanici |o--o| Veteriner : "hesabidir"
    Veteriner }o--o{ Hizmet : "verir"
    Veteriner }o--o{ UzmanlikAlani : "uzmanidir"
    Veteriner ||--o{ Musaitlik : "calisir"
    EvcilHayvan ||--o{ AsiKaydi : "asilanir"
    EvcilHayvan ||--o{ Randevu : "alir"
    Veteriner ||--o{ Randevu : "bakar"
    Hizmet ||--o{ Randevu : "icin"

    Kullanici {
        string Id PK
        string AdSoyad
        string Email
    }
    Klinik {
        int Id PK
        string Ad
        string Adres
        string Telefon
        TimeOnly AcilisSaati
        TimeOnly KapanisSaati
    }
    Hizmet {
        int Id PK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
    }
    UzmanlikAlani {
        int Id PK
        string Ad
    }
    Veteriner {
        int Id PK
        string AdSoyad
        string Telefon
        string KullaniciId FK
    }
    Musaitlik {
        int Id PK
        int VeterinerId FK
        DayOfWeek Gun
        TimeOnly BaslangicSaati
        TimeOnly BitisSaati
    }
    EvcilHayvan {
        int Id PK
        string Ad
        HayvanTuru Tur
        string Irk
        DateOnly DogumTarihi
        decimal Kilo
        string FotografYolu
        string SahipId FK
    }
    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        DateOnly YapilmaTarihi
        DateOnly SonrakiDozTarihi
    }
    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        DateTime BaslangicZamani
        int SureDakika
        decimal Ucret
        RandevuDurumu Durum
        string MuayeneNotu
    }
```

`Veteriner–Hizmet` ve `Veteriner–UzmanlikAlani` çoka-çok ilişkileri EF Core'un otomatik ara tablolarıyla (`HizmetVeteriner`, `UzmanlikAlaniVeteriner`) tutulur.

## Yol Haritası

- [x] Proje temeli: modeller, DbContext, ilk migration, başlangıç verisi, Identity rolleri
- [x] Giriş / kayıt / çıkış (Identity)
- [x] Hizmet CRUD + doğrulama (admin paneli, Türkçe sayı doğrulaması)
- [x] Veteriner CRUD (hizmet ve uzmanlık seçimi)
- [x] Veteriner müsaitlik saatleri (klinik saati ve çakışma kontrolü)
- [x] Evcil hayvan CRUD (üye sadece kendi hayvanlarını görür)
- [x] Aşı kartı ve aşı kayıtları (geciken/yaklaşan doz), hayvan fotoğrafı yükleme
- [ ] Randevu: çakışma kontrolü, onay/ret, muayene notu
- [ ] REST API (DTO, LINQ filtreleme ve raporlar)
- [ ] MCP sunucusu (en az 3 araç, yetkilendirmeli)
- [ ] Ekran görüntüleri, API örnekleri, MCP istemci görüntüsü
