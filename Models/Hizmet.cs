namespace VetKlinik.Models;

// Klinikte verilen hizmet: muayene, aşı, kısırlaştırma...
public class Hizmet
{
    public int Id { get; set; }
    public string Ad { get; set; } = "";
    public string? Aciklama { get; set; }

    // Süre çakışma hesabında kullanılır.
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }

    // Çoka-çok: bir hizmeti birden çok hekim verebilir.
    public List<Veteriner> Veterinerler { get; set; } = [];
}
