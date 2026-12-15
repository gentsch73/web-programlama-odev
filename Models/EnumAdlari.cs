using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace VetKlinik.Models;

// Enum'un ekranda görünecek adı: [Display(Name = "Köpek")] varsa onu, yoksa kendi adını verir.
public static class EnumAdlari
{
    public static string GorunenAd(this Enum deger)
    {
        var alan = deger.GetType().GetField(deger.ToString());
        return alan?.GetCustomAttribute<DisplayAttribute>()?.Name ?? deger.ToString();
    }
}
