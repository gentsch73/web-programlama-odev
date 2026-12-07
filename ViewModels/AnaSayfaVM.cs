using VetKlinik.Models;

namespace VetKlinik.ViewModels;

// Ana sayfanın ihtiyaç duyduğu üç veri tek pakette.
public class AnaSayfaVM
{
    public Klinik? Klinik { get; set; }
    public List<Hizmet> Hizmetler { get; set; } = [];
    public List<Veteriner> Veterinerler { get; set; } = [];
}
