using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using VetKlinik.Models;

namespace VetKlinik.ViewModels;

// Hekimin muayeneden sonra yazdığı not. Kaydedilince randevu "Tamamlandı" olur.
public class MuayeneNotuVM
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(2000, MinimumLength = 5, ErrorMessage = "{0} {2} ile {1} karakter arasında olmalı.")]
    [Display(Name = "Muayene notu")]
    public string Not { get; set; } = "";

    [BindNever] public Randevu? Randevu { get; set; }
}
