using System.ComponentModel.DataAnnotations;

namespace VetKlinik.ViewModels;

// Giriş formunun verisi.
public class GirisVM
{
    [Required(ErrorMessage = "{0} zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [Display(Name = "E-posta")]
    public string Eposta { get; set; } = "";

    [Required(ErrorMessage = "{0} zorunludur.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Sifre { get; set; } = "";

    [Display(Name = "Beni hatırla")]
    public bool BeniHatirla { get; set; }

    // Girişten sonra dönülecek sayfa (ör. /Randevu/Olustur).
    public string? DonusUrl { get; set; }
}
