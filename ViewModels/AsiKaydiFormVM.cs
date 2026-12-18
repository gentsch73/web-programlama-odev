using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace VetKlinik.ViewModels;

public class AsiKaydiFormVM
{
    public int Id { get; set; }

    // Gizli alan; controller bu hayvana erişim var mı diye ayrıca bakar.
    public int EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(60, MinimumLength = 2, ErrorMessage = "{0} {2} ile {1} karakter arasında olmalı.")]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = "";

    [Required(ErrorMessage = "{0} zorunludur.")]
    [Display(Name = "Yapılma Tarihi")]
    public DateOnly? YapilmaTarihi { get; set; }

    // Boş bırakılabilir: tek dozluk aşı.
    [Display(Name = "Sonraki Doz")]
    public DateOnly? SonrakiDozTarihi { get; set; }

    [BindNever]
    public string HayvanAdi { get; set; } = "";
}
