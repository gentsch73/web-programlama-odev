namespace VetKlinik.Servisler;

// Servis metotlarının ortak dönüş tipi: ya değer ya da hata mesajı.
// MVC hatayı sayfada gösterir, API 400/404 döner, MCP aracı mesajı yapay zekâya iletir.
public class Sonuc<T>
{
    public T? Deger { get; private init; }
    public string? Hata { get; private init; }

    // Kayıt yok ya da kullanıcının erişimi yok → API'de 404.
    public bool Bulunamadi { get; private init; }

    public bool Basarili => Hata is null;

    public static Sonuc<T> Tamam(T deger) => new() { Deger = deger };
    public static Sonuc<T> Gecersiz(string hata) => new() { Hata = hata };
    public static Sonuc<T> Yok(string hata) => new() { Hata = hata, Bulunamadi = true };
}
