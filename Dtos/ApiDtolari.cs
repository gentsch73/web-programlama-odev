using System.ComponentModel.DataAnnotations;
using VetKlinik.Models;
using VetKlinik.Servisler;

namespace VetKlinik.Dtos;

// API'nin dışarı verdiği/aldığı şekiller. Entity'ler doğrudan dönülmez:
// parola özeti gibi alanlar sızmasın, döngüsel ilişkiler (Hayvan → Randevu → Hayvan) JSON'u bozmasın.

public record HataDto(string Hata);

public record HizmetDto(int Id, string Ad, string? Aciklama, int SureDakika, decimal Ucret)
{
    public static HizmetDto Olustur(Hizmet h) => new(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret);
}

public record CalismaSaatiDto(string Gun, string Baslangic, string Bitis);

public record VeterinerDto(int Id, string AdSoyad, List<string> Uzmanliklar, List<HizmetDto> Hizmetler,
    List<CalismaSaatiDto> CalismaSaatleri)
{
    public static VeterinerDto Olustur(Veteriner v) => new(
        v.Id,
        v.AdSoyad,
        v.UzmanlikAlanlari.Select(u => u.Ad).OrderBy(a => a).ToList(),
        v.Hizmetler.OrderBy(h => h.Id).Select(HizmetDto.Olustur).ToList(),
        v.Musaitlikler
            .OrderBy(m => Gunler.Sira(m.Gun)).ThenBy(m => m.BaslangicSaati)
            .Select(m => new CalismaSaatiDto(Gunler.Ad(m.Gun), m.BaslangicSaati.ToString("HH:mm"), m.BitisSaati.ToString("HH:mm")))
            .ToList());
}

public record UygunHekimDto(int VeterinerId, string AdSoyad, List<string> Saatler)
{
    public static UygunHekimDto Olustur(UygunHekim u) =>
        new(u.VeterinerId, u.AdSoyad, u.Saatler.Select(s => s.ToString("HH:mm")).ToList());
}

public record HayvanDto(int Id, string Ad, string Tur, string Irk, DateOnly DogumTarihi, string Yas, decimal Kilo,
    string? FotografUrl)
{
    public static HayvanDto Olustur(EvcilHayvan h) =>
        new(h.Id, h.Ad, h.Tur.GorunenAd(), h.Irk, h.DogumTarihi, h.YasMetni, h.Kilo, h.FotografYolu);
}

public record AsiDto(int Id, string AsiAdi, DateOnly YapilmaTarihi, DateOnly? SonrakiDozTarihi);

public record YaklasanAsiDto(string AsiAdi, DateOnly Tarih, int KalanGun, bool Gecikmis);

public record AsiTakvimiDto(int HayvanId, string HayvanAdi, List<AsiDto> Gecmis, List<YaklasanAsiDto> Yaklasanlar)
{
    public static AsiTakvimiDto Olustur(AsiTakvimi t) => new(
        t.Hayvan.Id,
        t.Hayvan.Ad,
        t.Gecmis.Select(a => new AsiDto(a.Id, a.AsiAdi, a.YapilmaTarihi, a.SonrakiDozTarihi)).ToList(),
        t.Yaklasanlar.Select(y => new YaklasanAsiDto(y.AsiAdi, y.Tarih, y.KalanGun, y.Gecikmis)).ToList());
}

public record RandevuDto(int Id, DateTime Baslangic, DateTime Bitis, string Durum,
    int EvcilHayvanId, string? HayvanAdi, int HizmetId, string? HizmetAdi, int VeterinerId, string? HekimAdi,
    int SureDakika, decimal Ucret, string? SahipNotu, string? RedNedeni, string? MuayeneNotu)
{
    // Navigation'lar Include edilmiş olmalı.
    public static RandevuDto Olustur(Randevu r) => new(
        r.Id, r.BaslangicZamani, r.BitisZamani, r.Durum.GorunenAd(),
        r.EvcilHayvanId, r.EvcilHayvan?.Ad, r.HizmetId, r.Hizmet?.Ad, r.VeterinerId, r.Veteriner?.AdSoyad,
        r.SureDakika, r.Ucret, r.SahipNotu, r.RedNedeni, r.MuayeneNotu);
}

// POST /api/randevular gövdesi. [ApiController] bu kurallara uymayan isteği kendisi 400 ile geri çevirir.
public class RandevuOlusturDto
{
    [Required(ErrorMessage = "{0} zorunludur.")]
    public int? EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    public int? VeterinerId { get; set; }

    // Örn. "2026-12-21T10:30:00" (klinik saatiyle)
    [Required(ErrorMessage = "{0} zorunludur.")]
    public DateTime? Baslangic { get; set; }

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string? SahipNotu { get; set; }

    public RandevuIstegi Istek() =>
        new(EvcilHayvanId!.Value, HizmetId!.Value, VeterinerId!.Value, Baslangic!.Value, SahipNotu);
}

public record HizmetRaporuDto(int HizmetId, string HizmetAdi, int RandevuSayisi, int TamamlananSayisi, decimal Gelir);
