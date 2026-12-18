using System.Security.Claims;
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
}
