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

    // Setter'ı yok: tabloda sütun olmaz. "3 yaş" ya da "5 aylık" döner.
    public string YasMetni
    {
        get
        {
            var bugun = DateOnly.FromDateTime(DateTime.Today);
            var ay = (bugun.Year - DogumTarihi.Year) * 12 + bugun.Month - DogumTarihi.Month;
            if (bugun.Day < DogumTarihi.Day) ay--;   // ay günü henüz gelmediyse
            return ay >= 12 ? $"{ay / 12} yaş" : $"{Math.Max(ay, 0)} aylık";
        }
    }
}
