using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Servisler;

namespace VetKlinik.Mcp;

// MCP sunucusunun araçları. Yapay zekâ istemcisi (Claude Code, MCP Inspector...) bunları çağırır.
// - Kurallar MVC ve REST API'nin kullandığı servislerden gelir (RandevuServisi, AsiServisi, Erisim).
// - Kullanıcı, isteğin API anahtarından bulunur; araç sadece onun verisini görür.
// - Hata olursa McpException fırlatılır; mesajı istemciye "araç hatası" olarak gider.
// SDK her araç çağrısında bu sınıfın yeni bir örneğini DI ile oluşturur.
[McpServerToolType]
public class VetKlinikAraclari
{
    private readonly VetKlinikContext _db;
    private readonly RandevuServisi _randevular;
    private readonly AsiServisi _asilar;
    private readonly ClaimsPrincipal _kullanici;

    private static readonly CultureInfo Tr = Turkce.Kultur;

    public VetKlinikAraclari(VetKlinikContext db, RandevuServisi randevular, AsiServisi asilar,
        IHttpContextAccessor httpErisimi)
    {
        _db = db;
        _randevular = randevular;
        _asilar = asilar;
        // /mcp ucu [Authorize] ile korunuyor; buraya gelen istekte kullanıcı mutlaka var.
        _kullanici = httpErisimi.HttpContext?.User ?? throw new McpException("Oturum bulunamadı.");
    }

    [McpServerTool(Name = "hizmetleri_listele", ReadOnly = true, OpenWorld = false)]
    [Description("Klinikteki hizmetleri id, süre ve ücretleriyle; her hizmeti hangi hekimlerin verdiğini listeler. " +
                 "uygun_saatler ve randevu_olustur için gereken hizmetId buradan alınır.")]
    public async Task<string> HizmetleriListele()
    {
        var hizmetler = await _db.Hizmetler.Include(h => h.Veterinerler).OrderBy(h => h.Id).ToListAsync();
        var klinik = await _db.Klinikler.FirstAsync();

        var sb = new StringBuilder($"{klinik.Ad} ({klinik.AcilisSaati:HH:mm}-{klinik.KapanisSaati:HH:mm} arası açık)\n");
        foreach (var h in hizmetler)
        {
            var hekimler = string.Join(", ", h.Veterinerler.OrderBy(v => v.Id).Select(v => $"{v.AdSoyad} (hekim id {v.Id})"));
            sb.AppendLine($"- hizmetId {h.Id}: {h.Ad}, {h.SureDakika} dk, {h.Ucret.ToString("N2", Tr)} TL. Veren: {hekimler}");
        }
        return sb.ToString();
    }

    [McpServerTool(Name = "hayvanlarim", ReadOnly = true, OpenWorld = false)]
    [Description("Giriş yapan kullanıcının görebildiği evcil hayvanları (ad, tür, ırk, yaş, kilo) listeler.")]
    public async Task<string> Hayvanlarim()
    {
        var hayvanlar = await _db.KullanicininHayvanlari(_kullanici).OrderBy(h => h.Ad).ToListAsync();
        if (hayvanlar.Count == 0)
            return "Kayıtlı hayvanınız yok. Önce web sitesinden hayvan ekleyin.";

        return string.Join("\n", hayvanlar.Select(h =>
            $"- {h.Ad} (id {h.Id}): {h.Tur.GorunenAd()}, {h.Irk}, {h.YasMetni}, {h.Kilo.ToString("0.##", Tr)} kg"));
    }

    [McpServerTool(Name = "uygun_saatler", ReadOnly = true, OpenWorld = false)]
    [Description("Seçilen gün, seçilen hizmeti verebilecek hekimleri ve boş başlangıç saatlerini verir. " +
                 "Hizmetin süresi, klinik saatleri, hekimin çalışma saatleri ve mevcut randevular hesaba katılır.")]
    public async Task<string> UygunSaatler(
        [Description("Hizmet id'si (hizmetleri_listele aracından)")] int hizmetId,
        [Description("Tarih, yyyy-AA-gg biçiminde. Örn. 2026-12-21")] string tarih)
    {
        var gun = TarihCoz(tarih);
        var sonuc = await _randevular.UygunSaatlerAsync(hizmetId, gun);
        if (!sonuc.Basarili)
            throw new McpException(sonuc.Hata!);

        var baslik = $"{gun.ToString("d MMMM yyyy dddd", Tr)}";
        if (sonuc.Deger!.Count == 0)
            return $"{baslik}: bu hizmet için boş saat yok. Başka bir gün deneyin.";

        var sb = new StringBuilder($"{baslik} için boş saatler:\n");
        foreach (var h in sonuc.Deger)
            sb.AppendLine($"- {h.AdSoyad} (veterinerId {h.VeterinerId}): {string.Join(", ", h.Saatler.Select(s => s.ToString("HH:mm")))}");
        return sb.ToString();
    }

    [McpServerTool(Name = "asi_takvimi", ReadOnly = true, OpenWorld = false)]
    [Description("Adı verilen hayvanın aşı geçmişini ve yaklaşan/geciken dozlarını verir.")]
    public async Task<string> AsiTakvimi(
        [Description("Hayvanın adı, örn. Pamuk (büyük/küçük harf önemli değil). Aynı adlı iki hayvan varsa hayvanlarim'daki id.")] string hayvanAdi)
    {
        var sonuc = await _asilar.TakvimAsync(_kullanici, hayvanAdi);
        if (!sonuc.Basarili)
            throw new McpException(sonuc.Hata!);

        var t = sonuc.Deger!;
        var sb = new StringBuilder($"{t.Hayvan.Ad} ({t.Hayvan.Tur.GorunenAd()}, {t.Hayvan.YasMetni})\n");

        sb.AppendLine("Yaklaşan / geciken dozlar:");
        if (t.Yaklasanlar.Count == 0)
            sb.AppendLine("- Yok");
        foreach (var y in t.Yaklasanlar)
        {
            var durum = y.Gecikmis ? $"{-y.KalanGun} gün GECİKTİ" : y.KalanGun == 0 ? "BUGÜN" : $"{y.KalanGun} gün kaldı";
            sb.AppendLine($"- {y.AsiAdi}: {y.Tarih.ToString("d MMMM yyyy", Tr)} ({durum})");
        }

        sb.AppendLine("Yapılan aşılar (yeniden eskiye):");
        if (t.Gecmis.Count == 0)
            sb.AppendLine("- Kayıt yok");
        foreach (var a in t.Gecmis)
            sb.AppendLine($"- {a.YapilmaTarihi.ToString("d MMMM yyyy", Tr)}: {a.AsiAdi}");
        return sb.ToString();
    }

    [McpServerTool(Name = "randevu_olustur", ReadOnly = false, Destructive = false, OpenWorld = false)]
    [Description("Kullanıcının hayvanı için randevu talebi oluşturur (durum: Bekliyor, hekim onaylar). " +
                 "Saat uygun değilse nedenini (çakışma, çalışma saati dışı vb.) ve o günkü boş saatleri döner.")]
    public async Task<string> RandevuOlustur(
        [Description("Hayvanın adı, örn. Pamuk. Aynı adlı iki hayvan varsa hayvanlarim'daki id.")] string hayvanAdi,
        [Description("Hizmet id'si (hizmetleri_listele)")] int hizmetId,
        [Description("Hekim id'si (uygun_saatler ya da hizmetleri_listele)")] int veterinerId,
        [Description("Tarih, yyyy-AA-gg. Örn. 2026-12-21")] string tarih,
        [Description("Başlangıç saati, SS:dd. Örn. 10:30")] string saat,
        [Description("İsteğe bağlı şikâyet / not")] string? not = null)
    {
        var hayvanlar = await _db.KullanicininHayvanlari(_kullanici).AdaGoreAsync(hayvanAdi);
        if (hayvanlar.Count == 0)
            throw new McpException($"'{hayvanAdi}' adında bir hayvanınız bulunamadı.");
        if (hayvanlar.Count > 1)
            throw new McpException(
                $"'{hayvanAdi}' adında {hayvanlar.Count} hayvan var (id: {string.Join(", ", hayvanlar.Select(h => h.Id))}). Ad yerine id gönderin.");

        if (!TimeOnly.TryParseExact(saat.Trim(), ["HH:mm", "H:mm"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var s))
            throw new McpException("Saat SS:dd biçiminde olmalı, örn. 10:30.");

        var istek = new RandevuIstegi(hayvanlar[0].Id, hizmetId, veterinerId, TarihCoz(tarih).ToDateTime(s), not);
        var sonuc = await _randevular.OlusturAsync(_kullanici, istek);
        if (!sonuc.Basarili)
            throw new McpException(sonuc.Hata!);   // çakışma nedeni + boş saat önerisi

        var r = sonuc.Deger!;
        return $"Randevu talebi oluşturuldu (randevu id {r.Id}): {r.EvcilHayvan!.Ad}, {r.Hizmet!.Ad}, " +
               $"Vet. Hek. {r.Veteriner!.AdSoyad}, {r.BaslangicZamani.ToString("d MMMM yyyy dddd HH:mm", Tr)}-" +
               $"{r.BitisZamani:HH:mm}, {r.Ucret.ToString("N2", Tr)} TL. Durum: Bekliyor (hekim onayı bekleniyor).";
    }

    [McpServerTool(Name = "randevularim", ReadOnly = true, OpenWorld = false)]
    [Description("Kullanıcının randevularını durumlarıyla listeler. Hekim için kendisine alınan randevular gelir.")]
    public async Task<string> Randevularim(
        [Description("true: sadece bugün ve sonrası (varsayılan), false: geçmiş dahil hepsi")] bool sadeceYaklasan = true)
    {
        var sorgu = _db.KullanicininRandevulari(_kullanici);
        if (sadeceYaklasan)
        {
            var bugun = DateTime.Today;
            sorgu = sorgu.Where(r => r.BaslangicZamani >= bugun);
        }

        var randevular = await sorgu
            .Include(r => r.EvcilHayvan).Include(r => r.Hizmet).Include(r => r.Veteriner)
            .OrderBy(r => r.BaslangicZamani)
            .ToListAsync();
        if (randevular.Count == 0)
            return sadeceYaklasan ? "Yaklaşan randevu yok." : "Randevu kaydı yok.";

        return string.Join("\n", randevular.Select(r =>
            $"- id {r.Id}: {r.BaslangicZamani.ToString("d MMMM yyyy ddd HH:mm", Tr)}, {r.EvcilHayvan!.Ad}, {r.Hizmet!.Ad}, " +
            $"{r.Veteriner!.AdSoyad} → {r.Durum.GorunenAd()}" +
            (r.RedNedeni is null ? "" : $" (neden: {r.RedNedeni})")));
    }

    private static DateOnly TarihCoz(string tarih) =>
        DateOnly.TryParseExact(tarih.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun)
            ? gun
            : throw new McpException("Tarih yyyy-AA-gg biçiminde olmalı, örn. 2026-12-21.");
}
