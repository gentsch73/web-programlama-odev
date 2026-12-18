using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Servisler;

// "Kim neyi görebilir?" kuralı tek yerde.
// MVC, REST API ve MCP araçları hep bu iki metottan geçer.
// Başkasının kaydı sorguya hiç girmez; id elle yazılsa bile sonuç boş döner (404).
public static class Erisim
{
    public static string? KullaniciId(this ClaimsPrincipal kullanici) =>
        kullanici.FindFirstValue(ClaimTypes.NameIdentifier);

    // Admin: hepsi. Üye: kendi hayvanları. Veteriner: randevusuna gelen hayvanlar.
    public static IQueryable<EvcilHayvan> KullanicininHayvanlari(this VetKlinikContext db, ClaimsPrincipal kullanici)
    {
        if (kullanici.IsInRole(Roller.Admin))
            return db.EvcilHayvanlar;

        var id = kullanici.KullaniciId();
        if (kullanici.IsInRole(Roller.Veteriner))
            return db.EvcilHayvanlar.Where(h => h.Randevular.Any(r => r.Veteriner!.KullaniciId == id));

        return db.EvcilHayvanlar.Where(h => h.SahipId == id);
    }

    // Admin: hepsi. Veteriner: kendisine alınanlar. Üye: kendi hayvanlarının randevuları.
    public static IQueryable<Randevu> KullanicininRandevulari(this VetKlinikContext db, ClaimsPrincipal kullanici)
    {
        if (kullanici.IsInRole(Roller.Admin))
            return db.Randevular;

        var id = kullanici.KullaniciId();
        if (kullanici.IsInRole(Roller.Veteriner))
            return db.Randevular.Where(r => r.Veteriner!.KullaniciId == id);

        return db.Randevular.Where(r => r.EvcilHayvan!.SahipId == id);
    }

    // MCP'de yapay zekâ "Pamuk" gibi bir ad gönderir; aynı adlı iki hayvan varsa id de gönderebilir.
    // Kullanıcının hayvanı az olduğu için hepsi alınır, ad bellekte karşılaştırılır (SQLite Türkçe İ/ı bilmez).
    public static async Task<List<EvcilHayvan>> AdaGoreAsync(this IQueryable<EvcilHayvan> hayvanlar, string ad)
    {
        ad = ad.Trim();
        if (int.TryParse(ad, out var id))
            return await hayvanlar.Where(h => h.Id == id).ToListAsync();

        var liste = await hayvanlar.ToListAsync();
        return liste.Where(h => Turkce.HarfDuyarsiz.Equals(h.Ad, ad)).ToList();
    }
}
