namespace VetKlinik.Servisler;

// Hayvan fotoğrafını wwwroot/uploads/hayvanlar altına kaydeder ve siler.
public class FotografServisi
{
    public const int EnBuyukBoyut = 2 * 1024 * 1024; // 2 MB
    public const string IzinliUzantilar = ".jpg,.jpeg,.png,.webp";

    private const string Klasor = "uploads/hayvanlar";
    private readonly IWebHostEnvironment _ortam;

    public FotografServisi(IWebHostEnvironment ortam)
    {
        _ortam = ortam;
    }

    // Uygun değilse hata mesajı döner, uygunsa null.
    public string? Kontrol(IFormFile dosya)
    {
        if (dosya.Length == 0)
            return "Fotoğraf dosyası boş.";
        if (dosya.Length > EnBuyukBoyut)
            return "Fotoğraf en fazla 2 MB olabilir.";

        var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        if (!IzinliUzantilar.Split(',').Contains(uzanti))
            return "Sadece JPG, PNG veya WEBP yükleyebilirsiniz.";

        // Uzantı kolayca değiştirilir; dosyanın ilk baytlarına da bakıyoruz.
        if (!GercektenResimMi(dosya))
            return "Dosya geçerli bir resim değil.";

        return null;
    }

    // Kontrol'den geçmiş dosyayı kaydeder, "/uploads/hayvanlar/xxx.jpg" yolunu döner.
    public async Task<string> KaydetAsync(IFormFile dosya)
    {
        var klasor = Path.Combine(_ortam.WebRootPath, Klasor);
        Directory.CreateDirectory(klasor);

        // Kullanıcının verdiği dosya adını kullanmıyoruz (../ gibi hileler olmasın).
        var ad = Guid.NewGuid().ToString("N") + Path.GetExtension(dosya.FileName).ToLowerInvariant();
        await using var akis = File.Create(Path.Combine(klasor, ad));
        await dosya.CopyToAsync(akis);

        return $"/{Klasor}/{ad}";
    }

    public void Sil(string? yol)
    {
        if (string.IsNullOrEmpty(yol) || !yol.StartsWith($"/{Klasor}/"))
            return;

        var tamYol = Path.Combine(_ortam.WebRootPath, yol.TrimStart('/'));
        if (File.Exists(tamYol))
            File.Delete(tamYol);
    }

    // JPEG: FF D8 FF, PNG: 89 50 4E 47, WEBP: "RIFF" .... "WEBP"
    private static bool GercektenResimMi(IFormFile dosya)
    {
        var bas = new byte[12];
        using var akis = dosya.OpenReadStream();
        var okunan = akis.ReadAtLeast(bas, bas.Length, throwOnEndOfStream: false);
        if (okunan < bas.Length)
            return false;

        var jpeg = bas[0] == 0xFF && bas[1] == 0xD8 && bas[2] == 0xFF;
        var png = bas[0] == 0x89 && bas[1] == 0x50 && bas[2] == 0x4E && bas[3] == 0x47;
        var webp = bas[0] == 'R' && bas[1] == 'I' && bas[2] == 'F' && bas[3] == 'F'
                && bas[8] == 'W' && bas[9] == 'E' && bas[10] == 'B' && bas[11] == 'P';
        return jpeg || png || webp;
    }
}
