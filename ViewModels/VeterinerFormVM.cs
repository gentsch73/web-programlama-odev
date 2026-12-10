using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using VetKlinik.Models;

namespace VetKlinik.ViewModels;

// Hekim ekleme/düzenleme formu. Çoka-çok seçimler checkbox'tan id listesi olarak gelir.
public class VeterinerFormVM
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "{0} {2} ile {1} karakter arasında olmalı.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = "";

    // Sadece rakam, boşluk, +, -, ( ) ; 10-20 karakter.
    [RegularExpression(@"^[0-9 +()\-]{10,20}$", ErrorMessage = "Geçerli bir telefon numarası girin.")]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    // İşaretlenen checkbox'ların value'ları (id'ler).
    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> SeciliHizmetIdleri { get; set; } = [];

    [Display(Name = "Uzmanlık Alanları")]
    public List<int> SeciliUzmanlikIdleri { get; set; } = [];

    // Checkbox'ları çizmek için tüm seçenekler. Controller doldurur.
    // BindNever: formdan gönderilse bile alınmaz.
    [BindNever]
    public List<Hizmet> TumHizmetler { get; set; } = [];
    [BindNever]
    public List<UzmanlikAlani> TumUzmanliklar { get; set; } = [];
}
