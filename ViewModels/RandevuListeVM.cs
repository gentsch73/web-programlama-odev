using VetKlinik.Models;

namespace VetKlinik.ViewModels;

// Randevu listesi ve üstteki filtreler.
public class RandevuListeVM
{
    public List<Randevu> Randevular { get; set; } = [];
    public RandevuDurumu? Durum { get; set; }
    public string Zaman { get; set; } = "yaklasan";   // yaklasan | gecmis | tumu

    // Hekim için: saati geçmiş ama notu yazılmamış onaylı randevu sayısı.
    public int NotBekleyen { get; set; }
}
