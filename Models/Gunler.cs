using System.Globalization;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VetKlinik.Models;

// DayOfWeek için Türkçe ad ve pazartesiden başlayan sıralama.
public static class Gunler
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    // DayOfWeek.Monday → "Pazartesi"
    public static string Ad(DayOfWeek gun) => Tr.DateTimeFormat.GetDayName(gun);

    // DayOfWeek'te pazar 0'dır; (gün + 6) % 7 ile pazartesi 0, pazar 6 olur.
    public static int Sira(DayOfWeek gun) => ((int)gun + 6) % 7;

    // Gün seçme kutusu için: Pazartesi ... Pazar
    public static List<SelectListItem> Secenekler() =>
        Enum.GetValues<DayOfWeek>()
            .OrderBy(Sira)
            .Select(g => new SelectListItem(Ad(g), ((int)g).ToString()))
            .ToList();
}
