using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Servisler;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

// Admin paneli ve klinik ayarları.
[Authorize(Roles = Roller.Admin)]
public class YonetimController : Controller
{
    private readonly VetKlinikContext _db;
    private readonly UserManager<Kullanici> _kullanicilar;

    public YonetimController(VetKlinikContext db, UserManager<Kullanici> kullanicilar)
    {
        _db = db;
        _kullanicilar = kullanicilar;
    }

    // GET /Yonetim?baslangic=2026-12-01&bitis=2026-12-31 (tarihler sadece rapor için)
    public async Task<IActionResult> Index(DateOnly? baslangic, DateOnly? bitis)
    {
        ViewData["Title"] = "Yönetim Paneli";

        if (baslangic is not null && bitis is not null && bitis < baslangic)
        {
            TempData["Hata"] = "Bitiş tarihi başlangıçtan önce olamaz.";
            bitis = null;
        }

        var bugun = DateTime.Today;
        var yarin = bugun.AddDays(1);
        var vm = new PanelVM
        {
            UyeSayisi = (await _kullanicilar.GetUsersInRoleAsync(Roller.Uye)).Count,
            HayvanSayisi = await _db.EvcilHayvanlar.CountAsync(),
            HekimSayisi = await _db.Veterinerler.CountAsync(),
            HizmetSayisi = await _db.Hizmetler.CountAsync(),
            BugunkuRandevu = await _db.Randevular.CountAsync(r => r.BaslangicZamani >= bugun && r.BaslangicZamani < yarin
                                                                  && RandevuServisi.SaatDolduranlar.Contains(r.Durum)),
            Bekleyenler = await _db.Randevular
                .Where(r => r.Durum == RandevuDurumu.Bekliyor)
                .Include(r => r.EvcilHayvan).Include(r => r.Hizmet).Include(r => r.Veteriner)
                .OrderBy(r => r.BaslangicZamani)
                .Take(10)
                .ToListAsync(),
            Rapor = await HizmetRaporu.HesaplaAsync(_db, baslangic, bitis),
            Baslangic = baslangic,
            Bitis = bitis
        };
        return View(vm);
    }

    // GET /Yonetim/Klinik
    public async Task<IActionResult> Klinik()
    {
        ViewData["Title"] = "Klinik Ayarları";
        var k = await _db.Klinikler.FirstAsync();
        return View(new KlinikVM
        {
            Ad = k.Ad,
            Adres = k.Adres,
            Telefon = k.Telefon,
            AcilisSaati = k.AcilisSaati,
            KapanisSaati = k.KapanisSaati
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Klinik(KlinikVM vm)
    {
        ViewData["Title"] = "Klinik Ayarları";

        if (vm is { AcilisSaati: { } acilis, KapanisSaati: { } kapanis })
        {
            if (kapanis <= acilis)
                ModelState.AddModelError(nameof(vm.KapanisSaati), "Kapanış saati açılıştan sonra olmalı.");
            else
                await SaatKontrolu(acilis, kapanis);
        }

        if (!ModelState.IsValid)
            return View(vm);

        var k = await _db.Klinikler.FirstAsync();
        k.Ad = vm.Ad.Trim();
        k.Adres = vm.Adres.Trim();
        k.Telefon = vm.Telefon.Trim();
        k.AcilisSaati = vm.AcilisSaati!.Value;
        k.KapanisSaati = vm.KapanisSaati!.Value;
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Klinik bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // Saatler daraltılırsa dışarıda kalan hekim çalışma saati ya da ileri tarihli randevu olmamalı.
    private async Task SaatKontrolu(TimeOnly acilis, TimeOnly kapanis)
    {
        var disaridaKalanlar = await _db.Musaitlikler
            .Include(m => m.Veteriner)
            .Where(m => m.BaslangicSaati < acilis || m.BitisSaati > kapanis)
            .ToListAsync();
        foreach (var m in disaridaKalanlar.OrderBy(m => Gunler.Sira(m.Gun)).Take(5))
            ModelState.AddModelError("",
                $"{m.Veteriner?.AdSoyad}: {Gunler.Ad(m.Gun)} {m.BaslangicSaati:HH:mm}-{m.BitisSaati:HH:mm} çalışma saati yeni aralığın dışında kalıyor. Önce onu düzenleyin.");
        if (disaridaKalanlar.Count > 5)
            ModelState.AddModelError("", $"... ve {disaridaKalanlar.Count - 5} çalışma saati daha.");

        var simdi = DateTime.Now;
        var randevular = await _db.Randevular
            .Where(r => r.BaslangicZamani > simdi
                        && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi))
            .ToListAsync();
        var disarida = randevular.Count(r => TimeOnly.FromDateTime(r.BaslangicZamani) < acilis
                                             || r.BitisZamani > DateOnly.FromDateTime(r.BaslangicZamani).ToDateTime(kapanis));
        if (disarida > 0)
            ModelState.AddModelError("", $"Yeni saatlerin dışında kalan {disarida} ileri tarihli randevu var.");
    }
}
