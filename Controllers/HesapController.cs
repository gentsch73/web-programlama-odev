using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

// Giriş, kayıt ve çıkış.
public class HesapController : Controller
{
    private readonly UserManager<Kullanici> _kullanicilar;     // kullanıcı oluşturma, rol verme
    private readonly SignInManager<Kullanici> _girisYonetici;  // şifre kontrolü, giriş çerezi

    public HesapController(UserManager<Kullanici> kullanicilar, SignInManager<Kullanici> girisYonetici)
    {
        _kullanicilar = kullanicilar;
        _girisYonetici = girisYonetici;
    }

    // GET /Hesap/Giris?ReturnUrl=/gidilmek/istenen/sayfa
    public IActionResult Giris(string? returnUrl)
    {
        ViewData["Title"] = "Giriş Yap";
        return View(new GirisVM { DonusUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisVM girdi)
    {
        ViewData["Title"] = "Giriş Yap";
        if (!ModelState.IsValid)
            return View(girdi);

        // Kullanıcı adı = e-posta, bu yüzden e-postayla giriş yapılır.
        var sonuc = await _girisYonetici.PasswordSignInAsync(
            girdi.Eposta, girdi.Sifre, girdi.BeniHatirla, lockoutOnFailure: false);

        if (!sonuc.Succeeded)
        {
            // Hangisinin yanlış olduğu söylenmez; kayıtlı e-posta tahmin edilemesin.
            ModelState.AddModelError("", "E-posta veya şifre hatalı.");
            return View(girdi);
        }

        TempData["Mesaj"] = "Giriş yapıldı.";

        // Sadece kendi sitemizdeki bir adrese dön (başka siteye yönlendirme açığı olmasın).
        if (Url.IsLocalUrl(girdi.DonusUrl))
            return LocalRedirect(girdi.DonusUrl);

        return RedirectToAction("Index", "Home");
    }

    // GET /Hesap/Kayit
    public IActionResult Kayit()
    {
        ViewData["Title"] = "Kayıt Ol";
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitVM girdi)
    {
        ViewData["Title"] = "Kayıt Ol";
        if (!ModelState.IsValid)
            return View(girdi);

        var kullanici = new Kullanici
        {
            UserName = girdi.Eposta,
            Email = girdi.Eposta,
            AdSoyad = girdi.AdSoyad.Trim()
        };

        // Şifre düz yazılmaz; Identity hash'leyip saklar.
        var sonuc = await _kullanicilar.CreateAsync(kullanici, girdi.Sifre);

        if (!sonuc.Succeeded)
        {
            // Aynı e-posta iki hata üretir (kullanıcı adı + e-posta); Distinct ile bir kez göster.
            foreach (var hata in sonuc.Errors.Select(e => e.Description).Distinct())
                ModelState.AddModelError("", hata);
            return View(girdi);
        }

        // Kayıt olan herkes Üye olur. Veteriner hesaplarını admin açar.
        await _kullanicilar.AddToRoleAsync(kullanici, Roller.Uye);
        await _girisYonetici.SignInAsync(kullanici, isPersistent: false);

        TempData["Mesaj"] = $"Hoş geldin, {kullanici.AdSoyad}!";
        return RedirectToAction("Index", "Home");
    }

    // Çıkış POST ile yapılır: başka bir site link vererek kullanıcıyı çıkaramasın.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await _girisYonetici.SignOutAsync();
        TempData["Mesaj"] = "Çıkış yapıldı.";
        return RedirectToAction("Index", "Home");
    }

    // Giriş yapmış ama rolü yetmeyen kullanıcı buraya düşer.
    public IActionResult YetkisizErisim()
    {
        ViewData["Title"] = "Yetkisiz Erişim";
        return View();
    }
}
