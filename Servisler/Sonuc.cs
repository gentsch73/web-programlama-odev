namespace VetKlinik.Servisler;

// Servis metotlarının ortak dönüş tipi: ya değer ya da hata mesajı.
// MVC hatayı sayfada gösterir, API 400/403/404 döner, MCP aracı mesajı yapay zekâya iletir.
public class Sonuc<T>
{
    public T? Deger { get; private init; }
    public string? Hata { get; private init; }

    // Kayıt yok ya da kullanıcının erişimi yok → API'de 404.
    public bool Bulunamadi { get; private init; }

    // Kayıt görülüyor ama bu işlemi yapmaya rolü yetmiyor → API'de 403.
    public bool Yasak { get; private init; }

    public bool Basarili => Hata is null;

    public static Sonuc<T> Tamam(T deger) => new() { Deger = deger };
    public static Sonuc<T> Gecersiz(string hata) => new() { Hata = hata };
    public static Sonuc<T> Yok(string hata) => new() { Hata = hata, Bulunamadi = true };
    public static Sonuc<T> Yetkisiz(string hata) => new() { Hata = hata, Yasak = true };
}
