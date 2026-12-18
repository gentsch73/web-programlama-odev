using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Servisler;

// Bir aşının sıradaki dozu. KalanGun eksiyse tarih geçmiş demektir.
public record YaklasanAsi(string AsiAdi, DateOnly Tarih, int KalanGun)
{
    public bool Gecikmis => KalanGun < 0;
}

public record AsiTakvimi(EvcilHayvan Hayvan, List<AsiKaydi> Gecmis, List<YaklasanAsi> Yaklasanlar);

// Aşı kuralları tek yerde: MVC aşı kartı, REST API ve MCP asi_takvimi aracı bunu kullanır.
public class AsiServisi
{
    private readonly VetKlinikContext _db;

    public AsiServisi(VetKlinikContext db)
    {
        _db = db;
    }

    public async Task<Sonuc<AsiTakvimi>> TakvimAsync(ClaimsPrincipal kullanici, int hayvanId)
    {
        var hayvan = await _db.KullanicininHayvanlari(kullanici)
            .Include(h => h.AsiKayitlari)
            .FirstOrDefaultAsync(h => h.Id == hayvanId);

        return hayvan is null
            ? Sonuc<AsiTakvimi>.Yok("Hayvan bulunamadı.")
            : Sonuc<AsiTakvimi>.Tamam(TakvimOlustur(hayvan));
    }

    // MCP için: yapay zekâ id değil "Pamuk" gibi bir ad gönderir.
    public async Task<Sonuc<AsiTakvimi>> TakvimAsync(ClaimsPrincipal kullanici, string hayvanAdi)
    {
        // Kullanıcının hayvanları az; hepsini alıp adı bellekte karşılaştırıyoruz (Türkçe harfler için).
        var hayvanlar = (await _db.KullanicininHayvanlari(kullanici)
                .Include(h => h.AsiKayitlari)
                .ToListAsync())
            .Where(h => Turkce.HarfDuyarsiz.Equals(h.Ad, hayvanAdi.Trim()))
            .ToList();

        if (hayvanlar.Count == 0)
            return Sonuc<AsiTakvimi>.Yok($"'{hayvanAdi}' adında bir hayvanınız bulunamadı.");
        if (hayvanlar.Count > 1)
            return Sonuc<AsiTakvimi>.Gecersiz(
                $"'{hayvanAdi}' adında {hayvanlar.Count} hayvan var (id: {string.Join(", ", hayvanlar.Select(h => h.Id))}).");

        return Sonuc<AsiTakvimi>.Tamam(TakvimOlustur(hayvanlar[0]));
    }

    // Her aşının en son kaydına bakılır. Eski kaydın "sonraki doz" tarihi,
    // o aşı tekrar yapıldıysa artık geçerli değildir.
    private static AsiTakvimi TakvimOlustur(EvcilHayvan hayvan)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);

        var gecmis = hayvan.AsiKayitlari
            .OrderByDescending(a => a.YapilmaTarihi)
            .ToList();

        var yaklasanlar = gecmis
            .GroupBy(a => a.AsiAdi, Turkce.HarfDuyarsiz)
            .Select(g => g.First())                 // liste yeniden eskiye sıralı: ilk = en son
            .Where(a => a.SonrakiDozTarihi is not null)
            .Select(a => new YaklasanAsi(
                a.AsiAdi,
                a.SonrakiDozTarihi!.Value,
                a.SonrakiDozTarihi.Value.DayNumber - bugun.DayNumber))
            .OrderBy(y => y.Tarih)
            .ToList();

        return new AsiTakvimi(hayvan, gecmis, yaklasanlar);
    }

    // Form kuralları. Hatalı alanın adı ve mesajı döner; boş liste = sorun yok.
    public static List<(string Alan, string Mesaj)> Kontrol(AsiKaydi kayit, EvcilHayvan hayvan)
    {
        var hatalar = new List<(string, string)>();
        var bugun = DateOnly.FromDateTime(DateTime.Today);

        if (kayit.YapilmaTarihi > bugun)
            hatalar.Add((nameof(kayit.YapilmaTarihi), "Yapılma tarihi gelecekte olamaz. Planlanan doz için 'Sonraki Doz' alanını kullanın."));
        else if (kayit.YapilmaTarihi < hayvan.DogumTarihi)
            hatalar.Add((nameof(kayit.YapilmaTarihi), $"Yapılma tarihi doğum tarihinden ({hayvan.DogumTarihi:d MMMM yyyy}) önce olamaz."));

        if (kayit.SonrakiDozTarihi is { } sonraki && sonraki <= kayit.YapilmaTarihi)
            hatalar.Add((nameof(kayit.SonrakiDozTarihi), "Sonraki doz, yapılma tarihinden sonra olmalı."));

        return hatalar;
    }
}
