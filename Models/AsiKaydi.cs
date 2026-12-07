namespace VetKlinik.Models;

public class AsiKaydi
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    public string AsiAdi { get; set; } = "";
    public DateOnly YapilmaTarihi { get; set; }

    // Boşsa tekrar dozu yok demektir.
    public DateOnly? SonrakiDozTarihi { get; set; }
}
