using System.ComponentModel.DataAnnotations;

namespace VetKlinik.ViewModels;

// Klinik bilgileri ve çalışma saatleri (admin düzenler).
public class KlinikVM
{
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(80, MinimumLength = 3, ErrorMessage = "{0} {2} ile {1} karakter arasında olmalı.")]
    [Display(Name = "Klinik Adı")]
    public string Ad { get; set; } = "";

    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(200, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Adres")]
    public string Adres { get; set; } = "";

    [Required(ErrorMessage = "{0} zorunludur.")]
    [RegularExpression(@"^[0-9 ()+-]{7,20}$", ErrorMessage = "{0} sadece rakam, boşluk, +, -, ( ) içerebilir.")]
    [Display(Name = "Telefon")]
    public string Telefon { get; set; } = "";

    [Required(ErrorMessage = "{0} saati zorunludur.")]
    [Display(Name = "Açılış")]
    public TimeOnly? AcilisSaati { get; set; }

    [Required(ErrorMessage = "{0} saati zorunludur.")]
    [Display(Name = "Kapanış")]
    public TimeOnly? KapanisSaati { get; set; }
}
