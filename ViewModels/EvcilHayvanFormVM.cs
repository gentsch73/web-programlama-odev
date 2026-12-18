using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using VetKlinik.Models;

namespace VetKlinik.ViewModels;

// Evcil hayvan formu. SahipId burada YOK: sahip, giriş yapan kullanıcıdan alınır.
// Böylece kimse forma alan ekleyip başkası adına hayvan kaydedemez.
public class EvcilHayvanFormVM
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "{0} {2} ile {1} karakter arasında olmalı.")]
    [Display(Name = "Adı")]
    public string Ad { get; set; } = "";

    // Nullable: formda "Seçiniz" ile boş gelirse Required hata versin.
    [Required(ErrorMessage = "{0} seçin.")]
    [Display(Name = "Tür")]
    public HayvanTuru? Tur { get; set; }

    [Required(ErrorMessage = "{0} zorunludur. Bilinmiyorsa \"Melez\" yazabilirsiniz.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "{0} {2} ile {1} karakter arasında olmalı.")]
    [Display(Name = "Irk")]
    public string Irk { get; set; } = "";

    [Required(ErrorMessage = "{0} zorunludur.")]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly? DogumTarihi { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [Range(0.01, 500, ErrorMessage = "{0} {1} ile {2} kg arasında olmalı.")]
    [Display(Name = "Kilo (kg)")]
    public decimal? Kilo { get; set; }

    // İsteğe bağlı fotoğraf. Kontrolü FotografServisi yapar.
    [Display(Name = "Fotoğraf")]
    public IFormFile? Fotograf { get; set; }

    [Display(Name = "Mevcut fotoğrafı kaldır")]
    public bool FotografiKaldir { get; set; }

    // Düzenlemede eski fotoğrafı göstermek için; formdan alınmaz.
    [BindNever]
    public string? MevcutFotograf { get; set; }
}
