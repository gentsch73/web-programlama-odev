using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.ViewModels;

// Admin paneli: sayılar, bekleyen randevular ve hizmet raporu.
public class PanelVM
{
    public int UyeSayisi { get; set; }
    public int HayvanSayisi { get; set; }
    public int HekimSayisi { get; set; }
    public int HizmetSayisi { get; set; }
    public int BugunkuRandevu { get; set; }
    public List<Randevu> Bekleyenler { get; set; } = [];
    public List<HizmetRaporuDto> Rapor { get; set; } = [];
    public DateOnly? Baslangic { get; set; }
    public DateOnly? Bitis { get; set; }
}
