using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public enum RandevuDurumu
{
    Bekliyor,
    [Display(Name = "Onaylandı")] Onaylandi,
    Reddedildi,
    [Display(Name = "Tamamlandı")] Tamamlandi,
    [Display(Name = "İptal edildi")] IptalEdildi
}

public class Randevu
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }

    public DateTime BaslangicZamani { get; set; }

    // Süre ve ücret randevu anındaki değerleriyle kopyalanır.
    // Hizmetin fiyatı sonra değişse de eski randevunun ücreti değişmez.
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }

    // Setter'ı yok: tabloda sütun olmaz, her seferinde hesaplanır.
    public DateTime BitisZamani => BaslangicZamani.AddMinutes(SureDakika);

    // Her randevu "Bekliyor" doğar; admin ya da hekim onaylar/reddeder.
    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;
    public DateTime OlusturmaZamani { get; set; }

    public string? SahipNotu { get; set; }
    public string? RedNedeni { get; set; }

    // Randevu tamamlanınca hekimin girdiği not.
    public string? MuayeneNotu { get; set; }
}
