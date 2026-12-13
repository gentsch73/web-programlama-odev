using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using VetKlinik.Models;

namespace VetKlinik.ViewModels;

// Hekimin çalışma saatleri sayfası: mevcut aralıklar + yeni aralık formu.
public class MusaitlikVM
{
    // ---- Formdan gelenler ----
    public int VeterinerId { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; } = DayOfWeek.Monday;

    // Nullable: boş bırakılırsa 00:00 sayılmasın, Required hata versin.
    [Required(ErrorMessage = "{0} saati zorunludur.")]
    [Display(Name = "Başlangıç")]
    public TimeOnly? BaslangicSaati { get; set; }

    [Required(ErrorMessage = "{0} saati zorunludur.")]
    [Display(Name = "Bitiş")]
    public TimeOnly? BitisSaati { get; set; }

    // ---- Sayfayı çizmek için; controller doldurur ----
    [BindNever] public string HekimAdi { get; set; } = "";
    [BindNever] public List<Musaitlik> Mevcutlar { get; set; } = [];
    [BindNever] public Klinik? Klinik { get; set; }
}
