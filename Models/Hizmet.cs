using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

// Klinikte verilen hizmet: muayene, aşı, kısırlaştırma...
public class Hizmet
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(60, MinimumLength = 2, ErrorMessage = "{0} {2} ile {1} karakter arasında olmalı.")]
    [Display(Name = "Hizmet Adı")]
    public string Ad { get; set; } = "";

    [StringLength(250, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    // Süre çakışma hesabında kullanılır.
    // int/decimal zaten boş olamaz; Required yazınca mesaj Türkçe olur.
    [Required(ErrorMessage = "{0} zorunludur.")]
    [Range(5, 480, ErrorMessage = "{0} {1} ile {2} dakika arasında olmalı.")]
    [Display(Name = "Süre (dakika)")]
    public int SureDakika { get; set; }

    // typeof(decimal): sınırlar decimal olarak karşılaştırılsın.
    [Required(ErrorMessage = "{0} zorunludur.")]
    [Range(typeof(decimal), "0", "100000", ErrorMessage = "{0} {1} ile {2} TL arasında olmalı.")]
    [Display(Name = "Ücret (TL)")]
    public decimal Ucret { get; set; }

    // Çoka-çok: bir hizmeti birden çok hekim verebilir.
    public List<Veteriner> Veterinerler { get; set; } = [];
}
