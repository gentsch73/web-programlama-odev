using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using VetKlinik.Models;

namespace VetKlinik.ViewModels;

// Randevu reddedilirken sahibine gösterilecek neden.
public class RedVM
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(250, MinimumLength = 5, ErrorMessage = "{0} {2} ile {1} karakter arasında olmalı.")]
    [Display(Name = "Red nedeni")]
    public string Neden { get; set; } = "";

    [BindNever] public Randevu? Randevu { get; set; }
}
