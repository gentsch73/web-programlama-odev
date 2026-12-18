# VetKlinik – Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Öğrenci No** | B241210384 |
| **Ad Soyad** | Berkay Genç |
| **Ders Grubu** | _(doldurulacak)_ |
| **GitHub** | https://github.com/gentsch73/web-programlama-odev |

Sakarya Üniversitesi · Web Programlama · 2026-2027 Güz dönemi proje ödevi.

## İçindekiler

1. [Proje Hakkında](#proje-hakkında)
2. [Roller ve Yapabilecekleri](#roller-ve-yapabilecekleri)
3. [Kullanılan Teknolojiler](#kullanılan-teknolojiler)
4. [Çalıştırma](#çalıştırma)
5. [Mimari](#mimari)
6. [Randevu Kuralları](#randevu-kuralları)
7. [Güvenlik](#güvenlik)
8. [Veritabanı (ER Diyagramı)](#veritabanı-er-diyagramı)
9. [Ekran Görüntüleri](#ekran-görüntüleri)
10. [REST API](#rest-api)
11. [MCP Sunucusu](#mcp-sunucusu)
12. [Proje Yapısı](#proje-yapısı)

## Proje Hakkında

Tek bir veteriner kliniği için randevu ve hasta takip sistemi:

- Klinik, çalışma saatlerini ve verdiği hizmetleri (süre + ücret) tanımlar.
- Veteriner hekimlerin uzmanlık alanları, verebildiği hizmetler ve haftalık çalışma saatleri tutulur.
- Üyeler kayıt olur ve birden fazla evcil hayvan ekler (tür, ırk, doğum tarihi, kilo, isteğe bağlı fotoğraf). Her hayvanın aşı kartı vardır: aşı adı, yapılma tarihi, sonraki doz tarihi; geciken ve yaklaşan dozlar renkli gösterilir.
- Üye hayvanını, hizmeti ve hekimi seçerek randevu alır. Hizmet ve tarih seçilince hekimlerin boş saatleri listelenir. Sistem hizmetin süresini de hesaba katarak çakışmayı engeller ve nedenini açıklar.
- Randevu **Bekliyor** durumunda oluşur; admin ya da ilgili hekim onaylar veya gerekçe yazarak reddeder.
- Hekim, saati geçmiş randevuya muayene notu yazar ve randevu **Tamamlandı** olur.
- Aynı servis katmanı üç yerden kullanılır: MVC sayfaları, REST API ve yapay zekâ istemcileri için MCP sunucusu.

## Roller ve Yapabilecekleri

| Rol | Yapabilecekleri |
|---|---|
| **Admin** | Yönetim paneli (sayılar, onay bekleyen randevular, hizmet raporu), klinik bilgileri ve çalışma saatleri, hizmet / veteriner / çalışma saati CRUD, hekimlere giriş hesabı açma, tüm hayvanlar ve randevular, randevu onay / ret / silme |
| **Veteriner** | Sadece kendisine alınan randevuları görür, onaylar / reddeder, muayene notu yazar; hastası olan hayvanların aşı kartını görür ve aşı ekler |
| **Uye** | Kayıt olur, kendi hayvanlarını ve aşı kayıtlarını yönetir, randevu alır / değiştirir / iptal eder, red nedenini ve muayene notunu görür |

Her giriş yapmış kullanıcı **API Anahtarı** sayfasından REST API ve MCP için kendi anahtarını üretebilir.

## Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10), C#
- Entity Framework Core 10 (Code First + Migration), SQLite, LINQ
- ASP.NET Core Identity (roller: Admin, Veteriner, Uye)
- ModelContextProtocol.AspNetCore 2.5 (MCP sunucusu, Streamable HTTP)
- Bootstrap 5, jQuery, jQuery Validation (unobtrusive)

## Çalıştırma

Gereksinim: .NET 10 SDK.

```bash
git clone https://github.com/gentsch73/web-programlama-odev.git
cd web-programlama-odev
dotnet tool restore   # dotnet-ef aracını kurar (migration eklemek için gerekir)
dotnet run
```

Veritabanı (`vetklinik.db`) ilk çalıştırmada migration'larla otomatik oluşur. Başlangıç verisi: klinik bilgileri, 5 hizmet, 3 hekim, uzmanlık alanları ve hekimlerin çalışma saatleri.

**Admin girişi:** `b241210384@sakarya.edu.tr` / `sau`

- Yeni kullanıcılar **Kayıt Ol** sayfasından kaydolur ve otomatik olarak `Uye` rolünü alır.
- Hekim hesabı: Admin → Veterinerler → Detay → **Giriş Hesabı**. Hekim bu e-posta ve şifreyle giriş yapar, `Veteriner` rolünü alır.

## Mimari

```mermaid
flowchart LR
    T[Tarayıcı] --> MVC[MVC Controller'lar<br/>Randevu, EvcilHayvan, AsiKaydi, Yonetim...]
    P[Program / curl] --> API[REST API<br/>Controllers/Api]
    Y[Yapay zekâ istemcisi<br/>Claude Code, MCP Inspector] --> MCP[MCP sunucusu<br/>/mcp · Mcp/VetKlinikAraclari]
    MVC --> S
    API --> S
    MCP --> S
    S[Servis katmanı<br/>RandevuServisi · AsiServisi<br/>Erisim · HizmetRaporu] --> DB[(EF Core<br/>SQLite)]
```

Randevu kuralları, aşı takvimi ve "kim neyi görebilir" filtresi **tek yerde** (`Servisler/`) yazılır. Sayfa, API ve MCP aynı metotları çağırır, bu yüzden bir kural değişince üçünde birden değişir.

| Servis | Görevi |
|---|---|
| `Erisim` | `KullanicininHayvanlari`, `KullanicininRandevulari`: Admin hepsini, hekim kendi hastalarını / randevularını, üye kendi kayıtlarını görür |
| `RandevuServisi` | Boş saatleri hesaplar, randevu oluşturur / günceller, onay-ret-iptal-muayene notu kuralları |
| `AsiServisi` | Aşı geçmişi ve yaklaşan / geciken dozlar |
| `HizmetRaporu` | Hizmet bazında randevu sayısı ve gelir (LINQ `GroupBy`) |
| `Sonuc<T>` | Servisin cevabı: Tamam / Geçersiz (400) / Yok (404) / Yetkisiz (403) |

## Randevu Kuralları

Bir randevu talebi şu sırayla kontrol edilir; ilk bozulan kural Türkçe bir mesajla döner (randevu formu, API'de `400` ve MCP'de araç hatası olarak):

1. Hayvan kullanıcınındır, hizmet ve hekim vardır, hekim bu hizmeti verir.
2. Tarih geçmişte değildir ve en fazla 90 gün sonradır; saat 15 dakikalık adımlarla seçilir.
3. Randevu (başlangıç + hizmet süresi) klinik saatleri içindedir.
4. Hekim o gün çalışır ve randevu çalışma aralığının içine sığar.
5. Hekimin o saatlerde başka randevusu yoktur (reddedilen ve iptal edilen randevular saymaz).
6. Aynı hayvanın o saatte başka bir hekimde randevusu yoktur.

Çakışma kontrolü: iki aralık `[a, b)` ve `[c, d)` için `a < d && c < b` ise çakışır. Hizmet süresi `b` ve `d` değerlerini belirlediği için 30 dakikalık muayene 14:00'teki randevuyla 13:45'te de çakışır. Hata mesajı çakışan randevuyu ve o günün boş saatlerini söyler.

Aynı saate iki kişinin aynı anda randevu alması bir kilitle (`SemaphoreSlim`) önlenir: kontrol ve kayıt tek seferde yapılır.

Durumlar: **Bekliyor** → Onaylandı / Reddedildi / İptal edildi → (muayene notu yazılınca) **Tamamlandı**.

## Güvenlik

- **Başkasının verisi:** Her sorgu `Erisim` filtresinden geçer. URL'deki id değiştirilse bile başka üyenin hayvanı / randevusu **404** döner (kayıt var mı yok mu da belli olmaz).
- **Roller:** `[Authorize(Roles = ...)]` ile; yetkisiz istek sayfada "Yetkisiz Erişim"e, API'de `401` / `403` koduna gider (giriş sayfasına yönlendirilmez).
- **Formlar:** Tüm POST formlarında antiforgery token; istemci (jQuery Validation) ve sunucu (`ModelState` + servis kuralları) doğrulaması.
- **API anahtarı:** `vk_` + 64 hex karakter, rastgele üretilir ve sadece bir kez gösterilir. Veritabanında anahtarın kendisi değil **SHA-256 özeti** tutulur. Yeni anahtar üretilince eskisi geçersiz olur.
- **Gizli bilgiler:** Depoda parola / API anahtarı yok (ödevde istenen admin hesabı hariç). Yüklenen fotoğraflar ve veritabanı `.gitignore` içindedir.
- **Fotoğraf yükleme:** Sadece JPG / PNG / WEBP, en fazla 2 MB; dosya adı sunucuda rastgele verilir.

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
        string ApiAnahtariOzeti "SHA-256, benzersiz"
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
        string KullaniciId FK "giris hesabi (istege bagli)"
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
        int SureDakika "hizmetten kopyalanir"
        decimal Ucret "hizmetten kopyalanir"
        RandevuDurumu Durum
        DateTime OlusturmaZamani
        string SahipNotu
        string RedNedeni
        string MuayeneNotu
    }
```

- `Veteriner–Hizmet` ve `Veteriner–UzmanlikAlani` çoka-çok ilişkileri EF Core'un ara tablolarıyla (`HizmetVeteriner`, `UzmanlikAlaniVeteriner`) tutulur.
- Randevuya hizmetin o anki süresi ve ücreti kopyalanır; hizmetin fiyatı sonradan değişse de eski randevu ve raporlar bozulmaz.
- Kayıtlı randevusu olan hizmet / hekim / hayvan silinemez (`DeleteBehavior.Restrict`), kullanıcıya nedeni gösterilir.

## Ekran Görüntüleri

Görüntüler deneme verisiyle alınmıştır (`docs/ekranlar/`).

| | |
|---|---|
| **Ana sayfa** ![Ana sayfa](docs/ekranlar/01-ana-sayfa.png) | **Kayıt** ![Kayıt](docs/ekranlar/02-kayit.png) |
| **Üye · Hayvanlarım** ![Hayvanlarım](docs/ekranlar/03-hayvanlarim.png) | **Üye · Aşı kartı** (geciken / yaklaşan doz) ![Aşı kartı](docs/ekranlar/04-asi-karti.png) |
| **Üye · Randevu al** (boş saatler hizmet süresine göre) ![Randevu al](docs/ekranlar/05-randevu-al.png) | **Çakışma uyarısı** ![Çakışma](docs/ekranlar/06-cakisma-uyarisi.png) |
| **Üye · Randevularım** ![Randevularım](docs/ekranlar/07-randevularim.png) | **Randevu detayı ve muayene notu** ![Detay](docs/ekranlar/08-randevu-detay-muayene-notu.png) |
| **Hekim · Randevularım** (onay) ![Hekim](docs/ekranlar/09-hekim-randevulari.png) | **Hekim · Red formu** ![Red](docs/ekranlar/10-red-formu.png) |
| **Admin · Yönetim paneli** ![Panel](docs/ekranlar/11-yonetim-paneli.png) | **Admin · Klinik ayarları** ![Klinik](docs/ekranlar/12-klinik-ayarlari.png) |
| **Admin · Hizmetler** ![Hizmetler](docs/ekranlar/13-hizmetler.png) | **Admin · Veterinerler** ![Veterinerler](docs/ekranlar/14-veterinerler.png) |
| **Admin · Çalışma saatleri** ![Müsaitlik](docs/ekranlar/15-musaitlik.png) | **API anahtarı** ![API anahtarı](docs/ekranlar/16-api-anahtari.png) |

## REST API

Tüm cevaplar JSON'dur ve veritabanı varlıkları yerine **DTO** döner (`Dtos/ApiDtolari.cs`). Filtreler LINQ ile sorguya eklenir. Hatalarda gövde `{"hata": "..."}` biçimindedir; model doğrulama hataları `400 ValidationProblem` döner.

**Kimlik doğrulama:** Tarayıcıda giriş yapılmışsa çerez yeterlidir. Programdan çağırırken **API Anahtarı** sayfasından alınan anahtar başlıkta gönderilir:

```
Authorization: Bearer vk_...
```

| Metot | Adres | Yetki | Açıklama | Kodlar |
|---|---|---|---|---|
| GET | `/api/hizmetler?enFazlaSure=60` | Herkes | Hizmetler, süreye göre filtre | 200 |
| GET | `/api/veterinerler?uzmanlikId=&hizmetId=` | Herkes | Tüm hekimler; uzmanlık / hizmete göre filtre | 200 |
| GET | `/api/veterinerler/{id}` | Herkes | Hekim, hizmetleri ve çalışma saatleri | 200, 404 |
| GET | `/api/veterinerler/uygun?hizmetId=&tarih=` | Herkes | O gün o hizmeti verebilecek hekimler ve boş saatleri | 200, 400 |
| GET | `/api/hayvanlar` | Giriş | Kullanıcının görebildiği hayvanlar | 200, 401 |
| GET | `/api/hayvanlar/{id}` | Giriş | Tek hayvan | 200, 401, 404 |
| GET | `/api/hayvanlar/{id}/asilar` | Giriş | Aşı geçmişi + yaklaşan / geciken dozlar | 200, 401, 404 |
| GET | `/api/randevular?durum=&baslangic=&bitis=&hayvanId=` | Giriş | Randevular, durum / tarih / hayvan filtresi | 200, 400, 401 |
| GET | `/api/randevular/{id}` | Giriş | Tek randevu | 200, 401, 404 |
| POST | `/api/randevular` | Üye | Randevu talebi oluşturur | 201, 400, 401, 403, 404 |
| POST | `/api/randevular/{id}/iptal` | Üye | Randevuyu iptal eder | 200, 400, 401, 404 |
| GET | `/api/raporlar/hizmetler?baslangic=&bitis=` | Admin | Hizmet bazında randevu sayısı ve gelir | 200, 400, 401, 403 |

### Örnek: uygun hekimler

```http
GET /api/veterinerler/uygun?hizmetId=4&tarih=2026-12-23
```

```json
[
  {
    "veterinerId": 2,
    "adSoyad": "Mehmet Kaya",
    "saatler": ["10:00", "10:15", "10:30", "...", "16:45", "17:00"]
  }
]
```

60 dakikalık Diş Temizliği için son saat 17:00'dir, çünkü hekim 18:00'e kadar çalışır.

### Örnek: randevu oluşturma (201)

```http
POST /api/randevular
Authorization: Bearer vk_...
Content-Type: application/json

{
  "evcilHayvanId": 1,
  "hizmetId": 4,
  "veterinerId": 2,
  "baslangic": "2026-12-23T11:00:00",
  "sahipNotu": "Diş taşı var"
}
```

```http
HTTP/1.1 201 Created
Location: http://localhost:5037/api/randevular/9
Content-Type: application/json; charset=utf-8

{
  "id": 9,
  "baslangic": "2026-12-23T11:00:00",
  "bitis": "2026-12-23T12:00:00",
  "durum": "Bekliyor",
  "evcilHayvanId": 1,
  "hayvanAdi": "Pamuk",
  "hizmetId": 4,
  "hizmetAdi": "Diş Temizliği",
  "veterinerId": 2,
  "hekimAdi": "Mehmet Kaya",
  "sureDakika": 60,
  "ucret": 1500.0,
  "sahipNotu": "Diş taşı var",
  "redNedeni": null,
  "muayeneNotu": null
}
```

### Örnek: çakışma (400)

Aynı hekime 11:30'a 30 dakikalık muayene istenirse:

```http
HTTP/1.1 400 Bad Request

{
  "hata": "Mehmet Kaya 11:00-12:00 arasında başka bir randevuda; Genel Muayene 30 dakika sürdüğü için randevu 11:30-12:00 arasını kaplar ve bununla çakışıyor. Bu hekimin o günkü boş saatleri: 10:00, 10:15, 10:30, 12:00, 12:15, 12:30, 12:45, 13:00 ..."
}
```

### Örnek: aşı takvimi

```http
GET /api/hayvanlar/1/asilar
Authorization: Bearer vk_...
```

```json
{
  "hayvanId": 1,
  "hayvanAdi": "Pamuk",
  "gecmis": [
    { "id": 2, "asiAdi": "Kuduz", "yapilmaTarihi": "2026-12-02", "sonrakiDozTarihi": "2027-12-02" },
    { "id": 3, "asiAdi": "Karma (DHPPi)", "yapilmaTarihi": "2026-10-01", "sonrakiDozTarihi": "2026-12-10" }
  ],
  "yaklasanlar": [
    { "asiAdi": "Karma (DHPPi)", "tarih": "2026-12-10", "kalanGun": -8, "gecikmis": true },
    { "asiAdi": "Kuduz", "tarih": "2027-12-02", "kalanGun": 349, "gecikmis": false }
  ]
}
```

Başka bir üyenin hayvanı istenirse `404 {"hata": "Hayvan bulunamadı."}`, anahtar yoksa `401` döner.

### Örnek: hizmet raporu (Admin)

```http
GET /api/raporlar/hizmetler?baslangic=2026-12-01&bitis=2026-12-31
```

```json
[
  { "hizmetId": 1, "hizmetAdi": "Genel Muayene", "randevuSayisi": 3, "tamamlananSayisi": 1, "gelir": 500.0 },
  { "hizmetId": 2, "hizmetAdi": "Aşı Uygulaması", "randevuSayisi": 1, "tamamlananSayisi": 0, "gelir": 0 }
]
```

Reddedilen ve iptal edilen randevular sayılmaz; gelir sadece tamamlanan randevulardan hesaplanır. Üye anahtarıyla istenirse `403` döner.

## MCP Sunucusu

Uygulama, yapay zekâ istemcilerinin (Claude Code, Claude Desktop, MCP Inspector vb.) bağlanabileceği bir **MCP sunucusu** içerir. Adres `/mcp`, aktarım Streamable HTTP'dir.

- **Yetkilendirme:** `/mcp` uç noktası `RequireAuthorization` ile korunur; anahtarsız ya da yanlış anahtarla `401` döner. Araçlar `IHttpContextAccessor` ile giriş yapan kullanıcıyı alır ve `Erisim` filtresiyle **sadece o kullanıcının verisini** görür.
- **Aynı servis katmanı:** Araçlar `RandevuServisi` ve `AsiServisi`'ni çağırır; MVC ve API ile aynı kurallar geçerlidir.
- **Hatalar:** Kural bozulursa araç `McpException` fırlatır; mesaj (örneğin çakışma nedeni) yapay zekâya iletilir.

| Araç | Tür | Parametreler | Ne yapar |
|---|---|---|---|
| `hizmetleri_listele` | okuma | – | Hizmetler (id, süre, ücret) ve her hizmeti veren hekimler |
| `hayvanlarim` | okuma | – | Kullanıcının hayvanları |
| `uygun_saatler` | okuma | `hizmetId`, `tarih` | O gün hizmeti verebilecek hekimler ve boş saatleri |
| `asi_takvimi` | okuma | `hayvanAdi` | Aşı geçmişi, yaklaşan ve geciken dozlar |
| `randevu_olustur` | **yazma** | `hayvanAdi`, `hizmetId`, `veterinerId`, `tarih`, `saat`, `not?` | Randevu talebi oluşturur; uygun değilse nedenini ve boş saatleri döner |
| `randevularim` | okuma | `sadeceYaklasan` | Kullanıcının (hekim için kendisine alınan) randevuları |

Yapay zekâ hayvanı id yerine adıyla ("Pamuk") ister; ad büyük/küçük harf ve Türkçe İ/ı farkı gözetmeden eşleşir. Aynı adlı iki hayvan varsa araç id'leri söyler ve ad yerine id gönderilmesini ister.

### Bağlanma

1. Uygulamayı çalıştırın, üye olarak giriş yapın, sağ üstten **API Anahtarı → Yeni Anahtar Üret**.
2. Claude Code ile:

   ```bash
   claude mcp add --transport http vetklinik http://localhost:5037/mcp \
     --header "Authorization: Bearer vk_..."
   ```

   (`dotnet run` varsayılan olarak `http://localhost:5037` adresini kullanır.) Sonra Claude Code'a örneğin *"Pamuk'un aşı takvimi nasıl, 23 Aralık'ta genel muayene için boş saat var mı? Varsa Mehmet Bey'e 10:30'a randevu al."* yazılır.
3. MCP Inspector ile: `npx @modelcontextprotocol/inspector` → Transport: *Streamable HTTP*, URL: `http://localhost:5037/mcp`, Header: `Authorization: Bearer vk_...`.

### Örnek araç çıktıları

`uygun_saatler { "hizmetId": 1, "tarih": "2026-12-22" }`

```
22 Aralık 2026 Salı için boş saatler:
- Ayşe Yılmaz (veterinerId 1): 09:00, 09:15, ..., 16:30
- Zeynep Demir (veterinerId 3): 09:00, 09:15, ..., 12:30
```

`randevu_olustur { "hayvanAdi": "Pamuk", "hizmetId": 1, "veterinerId": 1, "tarih": "2026-12-22", "saat": "14:00" }`

```
Randevu talebi oluşturuldu (randevu id 7): Pamuk, Genel Muayene, Vet. Hek. Ayşe Yılmaz,
22 Aralık 2026 Salı 14:00-14:30, 500,00 TL. Durum: Bekliyor (hekim onayı bekleniyor).
```

Aynı hekime 14:15 istenirse araç hata döner:

```
Ayşe Yılmaz 14:00-14:30 arasında başka bir randevuda; Genel Muayene 30 dakika sürdüğü için
randevu 14:15-14:45 arasını kaplar ve bununla çakışıyor. Bu hekimin o günkü boş saatleri: 09:00, ...
```

### İstemci ekran görüntüsü

_(MCP istemcisinin araçları çağırdığı ekran görüntüsü eklenecek: `docs/ekranlar/mcp-istemci.png`)_

## Proje Yapısı

```
Controllers/        MVC controller'ları (Hesap, Hizmet, Veteriner, Musaitlik, EvcilHayvan, AsiKaydi, Randevu, Yonetim)
Controllers/Api/    REST API (Hizmetler, Veterinerler, Hayvanlar, Randevular, Raporlar)
Mcp/                MCP araçları (VetKlinikAraclari)
Servisler/          Ortak iş kuralları: RandevuServisi, AsiServisi, Erisim, HizmetRaporu, ApiAnahtari, FotografServisi
Dtos/               API cevap / istek sınıfları
Models/             EF Core varlıkları
ViewModels/         Form modelleri ve doğrulama kuralları
Data/               DbContext, başlangıç verisi, Türkçe Identity hataları
Migrations/         EF Core migration'ları
Views/              Razor sayfaları
wwwroot/js/         randevu.js (boş saatleri API'den çeker)
docs/ekranlar/      README ekran görüntüleri
```

## Yol Haritası

- [x] Proje temeli: modeller, DbContext, ilk migration, başlangıç verisi, Identity rolleri
- [x] Giriş / kayıt / çıkış (Identity)
- [x] Hizmet CRUD + doğrulama (admin paneli, Türkçe sayı doğrulaması)
- [x] Veteriner CRUD (hizmet ve uzmanlık seçimi)
- [x] Veteriner müsaitlik saatleri (klinik saati ve çakışma kontrolü)
- [x] Evcil hayvan CRUD (üye sadece kendi hayvanlarını görür)
- [x] Aşı kartı ve aşı kayıtları (geciken/yaklaşan doz), hayvan fotoğrafı yükleme
- [x] Randevu: boş saatler, çakışma kontrolü, onay/ret, iptal, muayene notu
- [x] Hekim giriş hesapları, yönetim paneli, klinik ayarları
- [x] REST API (DTO, LINQ filtreleme, rapor, durum kodları)
- [x] API anahtarı ve MCP sunucusu (6 araç, yetkilendirmeli)
- [x] Ekran görüntüleri ve API örnekleri
- [ ] MCP istemci ekran görüntüsü
