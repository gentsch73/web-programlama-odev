using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public enum HayvanTuru
{
    Kedi,
    [Display(Name = "Köpek")] Kopek,
    [Display(Name = "Kuş")] Kus,
    [Display(Name = "Tavşan")] Tavsan,
    Hamster,
    [Display(Name = "Sürüngen")] Surungen,
    [Display(Name = "Diğer")] Diger
}

public class EvcilHayvan
{
    public int Id { get; set; }
    public string Ad { get; set; } = "";
    public HayvanTuru Tur { get; set; }
    public string Irk { get; set; } = "";
    public DateOnly DogumTarihi { get; set; }
    public decimal Kilo { get; set; }

    // İsteğe bağlı fotoğrafın wwwroot altındaki yolu.
    public string? FotografYolu { get; set; }

    // Hayvanın sahibi. Yetki kontrolü bu alana bakar:
    // üye yalnızca SahipId'si kendisi olan hayvanları görür.
    public string SahipId { get; set; } = "";
    public Kullanici? Sahip { get; set; }

    public List<AsiKaydi> AsiKayitlari { get; set; } = [];
    public List<Randevu> Randevular { get; set; } = [];
}
