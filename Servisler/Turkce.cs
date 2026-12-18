using System.Globalization;

namespace VetKlinik.Servisler;

public static class Turkce
{
    public static readonly CultureInfo Kultur = new("tr-TR");

    // "pamuk" = "Pamuk", "şans" = "ŞANS". SQLite'ın lower()'ı Ş, Ç, İ gibi harfleri
    // küçültmediği için bu karşılaştırma bellekte yapılır.
    public static readonly StringComparer HarfDuyarsiz = StringComparer.Create(Kultur, ignoreCase: true);
}
