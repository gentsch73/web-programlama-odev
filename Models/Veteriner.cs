namespace VetKlinik.Models;

public class Veteriner
{
    public int Id { get; set; }
    public string AdSoyad { get; set; } = "";
    public string? Telefon { get; set; }

    // Hekimin giriş hesabı. Boş olabilir: hesabı olmayan hekim de tanımlanabilir.
    public string? KullaniciId { get; set; }
    public Kullanici? Kullanici { get; set; }

    // Çoka-çok ilişkiler: ara tabloları EF Core kendisi kurar.
    public List<Hizmet> Hizmetler { get; set; } = [];
    public List<UzmanlikAlani> UzmanlikAlanlari { get; set; } = [];

    // Bire-çok ilişkiler.
    public List<Musaitlik> Musaitlikler { get; set; } = [];
    public List<Randevu> Randevular { get; set; } = [];
}
