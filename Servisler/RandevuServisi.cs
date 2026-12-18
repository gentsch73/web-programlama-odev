using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Servisler;

// Bir hekimin seçilen gündeki boş başlangıç saatleri.
public record UygunHekim(int VeterinerId, string AdSoyad, List<TimeOnly> Saatler);

// Randevu almak/değiştirmek için gereken bilgi. MVC formu, API gövdesi ve MCP aracı bunu doldurur.
public record RandevuIstegi(int EvcilHayvanId, int HizmetId, int VeterinerId, DateTime Baslangic, string? SahipNotu);

// Randevu kuralları TEK YERDE. MVC, REST API ve MCP araçları hep bu sınıfı çağırır.
public class RandevuServisi
{
    public const int AdimDakika = 15;       // saatler 10:00, 10:15, 10:30 ... diye verilir
    public const int EnFazlaGunSonra = 90;

    // Bu durumdaki randevular hekimin saatini doldurur. Reddedilen ve iptal edilen saati boşaltır.
    public static readonly RandevuDurumu[] SaatDolduranlar =
        [RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi, RandevuDurumu.Tamamlandi];

    // Aynı anda gelen iki istek aynı boş saati alamasın: kontrol + kayıt sırayla yapılır.
    private static readonly SemaphoreSlim Kilit = new(1, 1);

    private readonly VetKlinikContext _db;

    public RandevuServisi(VetKlinikContext db)
    {
        _db = db;
    }

    // ---------- Uygun hekim ve saatler ----------

    public async Task<Sonuc<List<UygunHekim>>> UygunSaatlerAsync(int hizmetId, DateOnly tarih)
    {
        var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
        if (hizmet is null)
            return Sonuc<List<UygunHekim>>.Gecersiz("Hizmet bulunamadı.");

        var bugun = DateOnly.FromDateTime(DateTime.Today);
        if (tarih < bugun)
            return Sonuc<List<UygunHekim>>.Gecersiz("Geçmiş bir tarih seçilemez.");
        if (tarih > bugun.AddDays(EnFazlaGunSonra))
            return Sonuc<List<UygunHekim>>.Gecersiz($"En fazla {EnFazlaGunSonra} gün sonrası için randevu alınabilir.");

        var klinik = await _db.Klinikler.FirstAsync();
        var gunBas = tarih.ToDateTime(TimeOnly.MinValue);
        var gunSon = gunBas.AddDays(1);

        // Bu hizmeti veren hekimler; sadece o güne ait çalışma saatleri ve randevularıyla (filtered Include).
        var hekimler = await _db.Veterinerler
            .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
            .Include(v => v.Musaitlikler.Where(m => m.Gun == tarih.DayOfWeek))
            .Include(v => v.Randevular.Where(r => r.BaslangicZamani >= gunBas && r.BaslangicZamani < gunSon
                                                  && SaatDolduranlar.Contains(r.Durum)))
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();

        var liste = hekimler
            .Select(v => new UygunHekim(v.Id, v.AdSoyad,
                BosSaatler(tarih, hizmet.SureDakika, klinik, v.Musaitlikler, v.Randevular, haricRandevuId: 0)))
            .Where(u => u.Saatler.Count > 0)
            .ToList();

        return Sonuc<List<UygunHekim>>.Tamam(liste);
    }

    // Hekimin o günkü çalışma aralıklarını 15'er dakika ilerleyerek tarar. Bir saat uygunsa:
    // hizmet süresi aralığa ve klinik saatine sığar, başka randevuyla çakışmaz, geçmişte kalmamıştır.
    private static List<TimeOnly> BosSaatler(DateOnly tarih, int sure, Klinik klinik,
        IEnumerable<Musaitlik> musaitlikler, IEnumerable<Randevu> randevular, int haricRandevuId)
    {
        var simdi = DateTime.Now;
        var saatler = new List<TimeOnly>();

        foreach (var m in musaitlikler.Where(m => m.Gun == tarih.DayOfWeek).OrderBy(m => m.BaslangicSaati))
        {
            // Çalışma aralığı ile klinik saatinin kesişimi.
            var bas = tarih.ToDateTime(m.BaslangicSaati > klinik.AcilisSaati ? m.BaslangicSaati : klinik.AcilisSaati);
            var son = tarih.ToDateTime(m.BitisSaati < klinik.KapanisSaati ? m.BitisSaati : klinik.KapanisSaati);

            // 09:10 gibi bir başlangıç 09:15'e yuvarlanır.
            if (bas.Minute % AdimDakika != 0)
                bas = bas.AddMinutes(AdimDakika - bas.Minute % AdimDakika);

            for (var t = bas; t.AddMinutes(sure) <= son; t = t.AddMinutes(AdimDakika))
            {
                var bitis = t.AddMinutes(sure);
                // İki aralık çakışır ⇔ biri bitmeden diğeri başlamışsa.
                var dolu = randevular.Any(r => r.Id != haricRandevuId && t < r.BitisZamani && r.BaslangicZamani < bitis);
                if (t > simdi && !dolu)
                    saatler.Add(TimeOnly.FromDateTime(t));
            }
        }
        return saatler;
    }

    // ---------- Oluşturma ve güncelleme ----------

    public async Task<Sonuc<Randevu>> OlusturAsync(ClaimsPrincipal kullanici, RandevuIstegi istek)
    {
        if (!kullanici.IsInRole(Roller.Uye))
            return Sonuc<Randevu>.Yetkisiz("Randevuyu hayvan sahibi (üye) alır.");

        await Kilit.WaitAsync();
        try
        {
            // Her randevu "Bekliyor" doğar; admin ya da hekim onaylar.
            var randevu = new Randevu { Durum = RandevuDurumu.Bekliyor, OlusturmaZamani = DateTime.Now };

            var hata = await KurallariUygulaAsync(kullanici, istek, randevu);
            if (hata is not null)
                return Sonuc<Randevu>.Gecersiz(hata);

            _db.Randevular.Add(randevu);
            await _db.SaveChangesAsync();
            return Sonuc<Randevu>.Tamam(randevu);
        }
        finally
        {
            Kilit.Release();
        }
    }

    // Üye, henüz onaylanmamış randevusunun saatini/hekimini/hizmetini değiştirebilir.
    public async Task<Sonuc<Randevu>> GuncelleAsync(ClaimsPrincipal kullanici, int id, RandevuIstegi istek)
    {
        await Kilit.WaitAsync();
        try
        {
            var randevu = await BulAsync(kullanici, id);
            if (randevu is null)
                return Sonuc<Randevu>.Yok("Randevu bulunamadı.");
            if (!kullanici.IsInRole(Roller.Uye))
                return Sonuc<Randevu>.Yetkisiz("Randevuyu sadece sahibi değiştirebilir.");
            if (!Degistirilebilir(randevu))
                return Sonuc<Randevu>.Gecersiz("Sadece saati gelmemiş, bekleyen randevu değiştirilebilir.");

            var hata = await KurallariUygulaAsync(kullanici, istek, randevu);
            if (hata is not null)
                return Sonuc<Randevu>.Gecersiz(hata);

            await _db.SaveChangesAsync();
            return Sonuc<Randevu>.Tamam(randevu);
        }
        finally
        {
            Kilit.Release();
        }
    }

    // Tüm kontroller. Sorun yoksa randevunun alanlarını doldurur ve null döner;
    // sorun varsa nedenini (mümkünse boş saat önerisiyle) döner.
    private async Task<string?> KurallariUygulaAsync(ClaimsPrincipal kullanici, RandevuIstegi istek, Randevu randevu)
    {
        // 1) Hayvan bu kullanıcının mı?
        var sahipId = kullanici.KullaniciId();
        var hayvan = await _db.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == istek.EvcilHayvanId && h.SahipId == sahipId);
        if (hayvan is null)
            return "Hayvan bulunamadı. Randevuyu yalnızca hayvanın sahibi alabilir.";

        // 2) Hizmet ve hekim var mı, hekim bu hizmeti veriyor mu?
        var hizmet = await _db.Hizmetler.FindAsync(istek.HizmetId);
        if (hizmet is null)
            return "Hizmet bulunamadı.";

        var bas = istek.Baslangic;
        var bit = bas.AddMinutes(hizmet.SureDakika);    // hizmet süresi çakışma hesabına girer
        var gun = DateOnly.FromDateTime(bas);
        var gunBas = gun.ToDateTime(TimeOnly.MinValue);
        var gunSon = gunBas.AddDays(1);

        var hekim = await _db.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler.Where(m => m.Gun == bas.DayOfWeek))
            .Include(v => v.Randevular.Where(r => r.BaslangicZamani >= gunBas && r.BaslangicZamani < gunSon
                                                  && SaatDolduranlar.Contains(r.Durum)))
            .FirstOrDefaultAsync(v => v.Id == istek.VeterinerId);
        if (hekim is null)
            return "Hekim bulunamadı.";
        if (!hekim.Hizmetler.Any(h => h.Id == hizmet.Id))
            return $"{hekim.AdSoyad} '{hizmet.Ad}' hizmetini vermiyor.";

        // 3) Zaman: gelecekte, en fazla 90 gün sonra, 15 dakikalık adımda.
        if (bas <= DateTime.Now)
            return "Geçmiş bir zamana randevu alınamaz.";
        if (gun > DateOnly.FromDateTime(DateTime.Today).AddDays(EnFazlaGunSonra))
            return $"En fazla {EnFazlaGunSonra} gün sonrası için randevu alınabilir.";
        if (bas.Minute % AdimDakika != 0 || bas.Second != 0)
            return $"Randevular {AdimDakika} dakikalık aralıklarla verilir (örn. 10:00, 10:15, 10:30).";

        // 4) Klinik saati, hekimin çalışma saati ve hekimin diğer randevuları.
        var klinik = await _db.Klinikler.FirstAsync();
        var kaplar = $"{hizmet.Ad} {hizmet.SureDakika} dakika sürdüğü için randevu {bas:HH:mm}-{bit:HH:mm} arasını kaplar";
        string? hata = null;

        if (TimeOnly.FromDateTime(bas) < klinik.AcilisSaati || bit > gun.ToDateTime(klinik.KapanisSaati))
            hata = $"Klinik {klinik.AcilisSaati:HH:mm}-{klinik.KapanisSaati:HH:mm} arasında açık; {kaplar}.";
        else if (hekim.Musaitlikler.Count == 0)
            hata = $"{hekim.AdSoyad} {Gunler.Ad(bas.DayOfWeek)} günleri çalışmıyor.";
        else if (!hekim.Musaitlikler.Any(m => gun.ToDateTime(m.BaslangicSaati) <= bas && bit <= gun.ToDateTime(m.BitisSaati)))
        {
            var araliklar = string.Join(", ", hekim.Musaitlikler.OrderBy(m => m.BaslangicSaati)
                .Select(m => $"{m.BaslangicSaati:HH:mm}-{m.BitisSaati:HH:mm}"));
            hata = $"{hekim.AdSoyad} {Gunler.Ad(bas.DayOfWeek)} günü {araliklar} arasında çalışıyor; {kaplar}.";
        }
        else if (hekim.Randevular.FirstOrDefault(r => r.Id != randevu.Id && bas < r.BitisZamani && r.BaslangicZamani < bit) is { } cakisan)
        {
            hata = $"{hekim.AdSoyad} {cakisan.BaslangicZamani:HH:mm}-{cakisan.BitisZamani:HH:mm} arasında başka bir randevuda; " +
                   $"{kaplar} ve bununla çakışıyor.";
        }

        if (hata is not null)
        {
            // Kullanıcı boşuna denemesin: aynı gün bu hekimin boş saatlerini öner.
            var bos = BosSaatler(gun, hizmet.SureDakika, klinik, hekim.Musaitlikler, hekim.Randevular, randevu.Id);
            if (hekim.Musaitlikler.Count == 0)
                return hata;   // o gün hiç çalışmıyor, önerilecek saat yok
            return bos.Count == 0
                ? $"{hata} {hekim.AdSoyad} o gün bu hizmet için başka boş saati yok."
                : $"{hata} Bu hekimin o günkü boş saatleri: {string.Join(", ", bos.Take(8).Select(s => s.ToString("HH:mm")))}" +
                  (bos.Count > 8 ? " ..." : ".");
        }

        // 5) Aynı hayvanın o saatte başka bir hekimde randevusu olmasın.
        var hayvaninRandevulari = await _db.Randevular
            .Where(r => r.EvcilHayvanId == hayvan.Id && r.Id != randevu.Id && SaatDolduranlar.Contains(r.Durum)
                        && r.BaslangicZamani >= gunBas && r.BaslangicZamani < gunSon)
            .ToListAsync();
        if (hayvaninRandevulari.FirstOrDefault(r => bas < r.BitisZamani && r.BaslangicZamani < bit) is { } diger)
            return $"{hayvan.Ad} için {diger.BaslangicZamani:HH:mm}-{diger.BitisZamani:HH:mm} arasında başka bir randevu var.";

        // Her şey uygun. Süre ve ücret o anki değerleriyle kopyalanır.
        randevu.EvcilHayvan = hayvan;
        randevu.Hizmet = hizmet;
        randevu.Veteriner = hekim;
        randevu.BaslangicZamani = bas;
        randevu.SureDakika = hizmet.SureDakika;
        randevu.Ucret = hizmet.Ucret;
        randevu.SahipNotu = string.IsNullOrWhiteSpace(istek.SahipNotu) ? null : istek.SahipNotu.Trim();
        return null;
    }

    // ---------- Durum değişiklikleri ----------

    // Hangi durumda ne yapılabilir? Servis bu kurallarla kontrol eder,
    // sayfalar da aynı metotlarla hangi butonu göstereceğine karar verir.
    public static bool Degistirilebilir(Randevu r) =>
        r.Durum == RandevuDurumu.Bekliyor && r.BaslangicZamani > DateTime.Now;

    public static bool Onaylanabilir(Randevu r) =>
        r.Durum == RandevuDurumu.Bekliyor && r.BaslangicZamani > DateTime.Now;

    public static bool Reddedilebilir(Randevu r) =>
        r.Durum == RandevuDurumu.Bekliyor;

    public static bool IptalEdilebilir(Randevu r) =>
        r.Durum is (RandevuDurumu.Bekliyor or RandevuDurumu.Onaylandi) && r.BaslangicZamani > DateTime.Now;

    // Saati gelmiş onaylı randevu notla tamamlanır; tamamlanmışın notu düzeltilebilir.
    public static bool NotYazilabilir(Randevu r) =>
        r.Durum is (RandevuDurumu.Onaylandi or RandevuDurumu.Tamamlandi) && r.BaslangicZamani <= DateTime.Now;

    // Randevu, kullanıcının görebildikleri arasında aranır (Erisim.cs). Başkasınınki → bulunamadı.
    private Task<Randevu?> BulAsync(ClaimsPrincipal kullanici, int id) =>
        _db.KullanicininRandevulari(kullanici)
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .FirstOrDefaultAsync(r => r.Id == id);

    // Admin ya da ilgili hekim onaylar. (Hekim filtresi sadece kendi randevularını getirir.)
    public async Task<Sonuc<Randevu>> OnaylaAsync(ClaimsPrincipal kullanici, int id)
    {
        var randevu = await BulAsync(kullanici, id);
        if (randevu is null)
            return Sonuc<Randevu>.Yok("Randevu bulunamadı.");
        if (!kullanici.IsInRole(Roller.Admin) && !kullanici.IsInRole(Roller.Veteriner))
            return Sonuc<Randevu>.Yetkisiz("Randevuyu admin ya da ilgili hekim onaylar.");
        if (!Onaylanabilir(randevu))
            return Sonuc<Randevu>.Gecersiz($"Sadece saati gelmemiş, bekleyen randevu onaylanabilir (şu an: {randevu.Durum.GorunenAd()}).");

        randevu.Durum = RandevuDurumu.Onaylandi;
        await _db.SaveChangesAsync();
        return Sonuc<Randevu>.Tamam(randevu);
    }

    public async Task<Sonuc<Randevu>> ReddetAsync(ClaimsPrincipal kullanici, int id, string neden)
    {
        var randevu = await BulAsync(kullanici, id);
        if (randevu is null)
            return Sonuc<Randevu>.Yok("Randevu bulunamadı.");
        if (!kullanici.IsInRole(Roller.Admin) && !kullanici.IsInRole(Roller.Veteriner))
            return Sonuc<Randevu>.Yetkisiz("Randevuyu admin ya da ilgili hekim reddeder.");
        if (!Reddedilebilir(randevu))
            return Sonuc<Randevu>.Gecersiz($"Sadece bekleyen randevu reddedilebilir (şu an: {randevu.Durum.GorunenAd()}).");
        if (string.IsNullOrWhiteSpace(neden))
            return Sonuc<Randevu>.Gecersiz("Red nedeni yazın.");

        randevu.Durum = RandevuDurumu.Reddedildi;   // saat yeniden boşa çıkar
        randevu.RedNedeni = neden.Trim();
        await _db.SaveChangesAsync();
        return Sonuc<Randevu>.Tamam(randevu);
    }

    // Üye kendi randevusunu, saati gelmeden iptal eder.
    public async Task<Sonuc<Randevu>> IptalEtAsync(ClaimsPrincipal kullanici, int id)
    {
        var randevu = await BulAsync(kullanici, id);
        if (randevu is null)
            return Sonuc<Randevu>.Yok("Randevu bulunamadı.");
        if (!kullanici.IsInRole(Roller.Uye))
            return Sonuc<Randevu>.Yetkisiz("Randevuyu sadece sahibi iptal edebilir.");
        if (!IptalEdilebilir(randevu))
            return Sonuc<Randevu>.Gecersiz($"Sadece saati gelmemiş, bekleyen ya da onaylı randevu iptal edilebilir (şu an: {randevu.Durum.GorunenAd()}).");

        randevu.Durum = RandevuDurumu.IptalEdildi;
        await _db.SaveChangesAsync();
        return Sonuc<Randevu>.Tamam(randevu);
    }

    // Hekim, saati gelmiş onaylı randevuyu notla tamamlar; tamamlanmış randevunun notunu düzeltebilir.
    public async Task<Sonuc<Randevu>> MuayeneNotuYazAsync(ClaimsPrincipal kullanici, int id, string not)
    {
        var randevu = await BulAsync(kullanici, id);
        if (randevu is null)
            return Sonuc<Randevu>.Yok("Randevu bulunamadı.");
        if (!kullanici.IsInRole(Roller.Veteriner))
            return Sonuc<Randevu>.Yetkisiz("Muayene notunu randevunun hekimi yazar.");
        if (!NotYazilabilir(randevu))
            return Sonuc<Randevu>.Gecersiz("Muayene notu, saati gelmiş onaylı ya da tamamlanmış randevuya yazılır.");
        if (string.IsNullOrWhiteSpace(not))
            return Sonuc<Randevu>.Gecersiz("Muayene notu boş olamaz.");

        randevu.MuayeneNotu = not.Trim();
        randevu.Durum = RandevuDurumu.Tamamlandi;
        await _db.SaveChangesAsync();
        return Sonuc<Randevu>.Tamam(randevu);
    }

    // Admin hatalı bir kaydı tamamen silebilir.
    public async Task<Sonuc<Randevu>> SilAsync(ClaimsPrincipal kullanici, int id)
    {
        var randevu = await BulAsync(kullanici, id);
        if (randevu is null)
            return Sonuc<Randevu>.Yok("Randevu bulunamadı.");
        if (!kullanici.IsInRole(Roller.Admin))
            return Sonuc<Randevu>.Yetkisiz("Randevuyu sadece admin silebilir.");

        _db.Randevular.Remove(randevu);
        await _db.SaveChangesAsync();
        return Sonuc<Randevu>.Tamam(randevu);
    }
}
