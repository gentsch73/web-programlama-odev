using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using VetKlinik.Models;
using VetKlinik.Servisler;

namespace VetKlinik.ViewModels;

// Randevu al / değiştir formu. Kuralların hepsi RandevuServisi'nde; burada sadece "boş mu" kontrolü var.
public class RandevuFormVM
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} seçin.")]
    [Display(Name = "Hayvan")]
    public int? EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "{0} seçin.")]
    [Display(Name = "Hizmet")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "{0} seçin.")]
    [Display(Name = "Hekim")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "{0} seçin.")]
    [Display(Name = "Tarih")]
    public DateOnly? Tarih { get; set; }

    [Required(ErrorMessage = "{0} seçin.")]
    [Display(Name = "Saat")]
    public TimeOnly? Saat { get; set; }

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Şikâyet / not (isteğe bağlı)")]
    public string? SahipNotu { get; set; }

    // ---- Seçim kutuları için; controller doldurur ----
    [BindNever] public List<EvcilHayvan> Hayvanlar { get; set; } = [];
    [BindNever] public List<Hizmet> Hizmetler { get; set; } = [];
    [BindNever] public List<Veteriner> Hekimler { get; set; } = [];   // Hizmetler dahil

    // Doğrulamadan geçtikten sonra çağrılır; o yüzden ! güvenli.
    public RandevuIstegi Istek() => new(EvcilHayvanId!.Value, HizmetId!.Value, VeterinerId!.Value,
        Tarih!.Value.ToDateTime(Saat!.Value), SahipNotu);
}
