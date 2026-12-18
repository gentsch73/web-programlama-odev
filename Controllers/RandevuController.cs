using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Servisler;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

// Randevu sayfaları. Kurallar RandevuServisi'nde; controller sadece formu alır, sonucu gösterir.
// Kim hangi randevuyu görür: Servisler/Erisim.cs (admin hepsi, hekim kendisininkiler, üye kendi hayvanlarınınkiler).
[Authorize]
public class RandevuController : Controller
{
    private readonly VetKlinikContext _db;
    private readonly RandevuServisi _randevular;

    public RandevuController(VetKlinikContext db, RandevuServisi randevular)
    {
        _db = db;
        _randevular = randevular;
    }

    // GET /Randevu?durum=Bekliyor&zaman=yaklasan
    public async Task<IActionResult> Index(RandevuDurumu? durum, string zaman = "yaklasan")
    {
        ViewData["Title"] = User.IsInRole(Roller.Admin) ? "Randevular" : "Randevularım";

        var sorgu = _db.KullanicininRandevulari(User)
            .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .AsQueryable();

        if (durum is not null)
            sorgu = sorgu.Where(r => r.Durum == durum);

        // "Yaklaşan" bugünü de kapsar: hekim, saati geçen bugünkü randevuya not yazabilsin.
        var bugun = DateTime.Today;
        sorgu = zaman switch
        {
            "gecmis" => sorgu.Where(r => r.BaslangicZamani < bugun).OrderByDescending(r => r.BaslangicZamani),
            "tumu" => sorgu.OrderByDescending(r => r.BaslangicZamani),
            _ => sorgu.Where(r => r.BaslangicZamani >= bugun).OrderBy(r => r.BaslangicZamani)
        };

        var simdi = DateTime.Now;
        var vm = new RandevuListeVM
        {
            Randevular = await sorgu.ToListAsync(),
            Durum = durum,
            Zaman = zaman is "gecmis" or "tumu" ? zaman : "yaklasan",
            NotBekleyen = User.IsInRole(Roller.Veteriner)
                ? await _db.KullanicininRandevulari(User)
                    .CountAsync(r => r.Durum == RandevuDurumu.Onaylandi && r.BaslangicZamani <= simdi)
                : 0
        };
        return View(vm);
    }

    // GET /Randevu/Detay/5
    public async Task<IActionResult> Detay(int id)
    {
        var randevu = await _db.KullanicininRandevulari(User)
            .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (randevu is null)
            return NotFound();

        ViewData["Title"] = "Randevu Detayı";
        return View(randevu);
    }

    // ---------- Üye: randevu al / değiştir / iptal ----------

    // GET /Randevu/Al?hayvanId=3&hizmetId=1 (ikisi de isteğe bağlı, formu önceden doldurur)
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Al(int? hayvanId, int? hizmetId)
    {
        var vm = new RandevuFormVM
        {
            EvcilHayvanId = hayvanId,
            HizmetId = hizmetId,
            Tarih = DateOnly.FromDateTime(DateTime.Today.AddDays(1))
        };
        await ListeleriDoldurAsync(vm);

        if (vm.Hayvanlar.Count == 0)
        {
            TempData["Hata"] = "Randevu almak için önce hayvanınızı ekleyin.";
            return RedirectToAction("Ekle", "EvcilHayvan");
        }

        ViewData["Title"] = "Randevu Al";
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Al(RandevuFormVM vm)
    {
        ViewData["Title"] = "Randevu Al";

        if (ModelState.IsValid)
        {
            var sonuc = await _randevular.OlusturAsync(User, vm.Istek());
            if (sonuc.Basarili)
            {
                TempData["Mesaj"] = "Randevu talebiniz alındı. Hekim onayladığında durumu \"Onaylandı\" olacak.";
                return RedirectToAction(nameof(Detay), new { id = sonuc.Deger!.Id });
            }
            // Çakışma vb. nedeni formun üstünde göster.
            ModelState.AddModelError("", sonuc.Hata!);
        }

        await ListeleriDoldurAsync(vm);
        return View(vm);
    }

    // GET /Randevu/Duzenle/5
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Duzenle(int id)
    {
        var randevu = await _db.KullanicininRandevulari(User).FirstOrDefaultAsync(r => r.Id == id);
        if (randevu is null)
            return NotFound();
        if (!RandevuServisi.Degistirilebilir(randevu))
        {
            TempData["Hata"] = "Sadece saati gelmemiş, bekleyen randevu değiştirilebilir.";
            return RedirectToAction(nameof(Detay), new { id });
        }

        var vm = new RandevuFormVM
        {
            Id = randevu.Id,
            EvcilHayvanId = randevu.EvcilHayvanId,
            HizmetId = randevu.HizmetId,
            VeterinerId = randevu.VeterinerId,
            Tarih = DateOnly.FromDateTime(randevu.BaslangicZamani),
            Saat = TimeOnly.FromDateTime(randevu.BaslangicZamani),
            SahipNotu = randevu.SahipNotu
        };
        await ListeleriDoldurAsync(vm);

        ViewData["Title"] = "Randevuyu Değiştir";
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Duzenle(int id, RandevuFormVM vm)
    {
        if (id != vm.Id)
            return NotFound();

        ViewData["Title"] = "Randevuyu Değiştir";

        if (ModelState.IsValid)
        {
            var sonuc = await _randevular.GuncelleAsync(User, id, vm.Istek());
            if (sonuc.Bulunamadi)
                return NotFound();
            if (sonuc.Basarili)
            {
                TempData["Mesaj"] = "Randevu güncellendi.";
                return RedirectToAction(nameof(Detay), new { id });
            }
            ModelState.AddModelError("", sonuc.Hata!);
        }

        await ListeleriDoldurAsync(vm);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Iptal(int id) =>
        SonucuGoster(await _randevular.IptalEtAsync(User, id), "Randevu iptal edildi.", id);

    // ---------- Admin / hekim: onayla, reddet ----------

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{Roller.Admin},{Roller.Veteriner}")]
    public async Task<IActionResult> Onayla(int id) =>
        SonucuGoster(await _randevular.OnaylaAsync(User, id), "Randevu onaylandı.", id);

    // GET /Randevu/Reddet/5 → neden formu
    [Authorize(Roles = $"{Roller.Admin},{Roller.Veteriner}")]
    public async Task<IActionResult> Reddet(int id)
    {
        var randevu = await DetayliBulAsync(id);
        if (randevu is null)
            return NotFound();
        if (!RandevuServisi.Reddedilebilir(randevu))
        {
            TempData["Hata"] = "Sadece bekleyen randevu reddedilebilir.";
            return RedirectToAction(nameof(Detay), new { id });
        }

        ViewData["Title"] = "Randevuyu Reddet";
        return View(new RedVM { Id = id, Randevu = randevu });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{Roller.Admin},{Roller.Veteriner}")]
    public async Task<IActionResult> Reddet(int id, RedVM vm)
    {
        if (id != vm.Id)
            return NotFound();

        if (!ModelState.IsValid)
        {
            vm.Randevu = await DetayliBulAsync(id);
            if (vm.Randevu is null)
                return NotFound();
            ViewData["Title"] = "Randevuyu Reddet";
            return View(vm);
        }

        return SonucuGoster(await _randevular.ReddetAsync(User, id, vm.Neden), "Randevu reddedildi.", id);
    }

    // ---------- Hekim: muayene notu ----------

    // GET /Randevu/MuayeneNotu/5
    [Authorize(Roles = Roller.Veteriner)]
    public async Task<IActionResult> MuayeneNotu(int id)
    {
        var randevu = await DetayliBulAsync(id);
        if (randevu is null)
            return NotFound();
        if (!RandevuServisi.NotYazilabilir(randevu))
        {
            TempData["Hata"] = "Muayene notu, saati gelmiş onaylı ya da tamamlanmış randevuya yazılır.";
            return RedirectToAction(nameof(Detay), new { id });
        }

        ViewData["Title"] = "Muayene Notu";
        return View(new MuayeneNotuVM { Id = id, Not = randevu.MuayeneNotu ?? "", Randevu = randevu });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Veteriner)]
    public async Task<IActionResult> MuayeneNotu(int id, MuayeneNotuVM vm)
    {
        if (id != vm.Id)
            return NotFound();

        if (!ModelState.IsValid)
        {
            vm.Randevu = await DetayliBulAsync(id);
            if (vm.Randevu is null)
                return NotFound();
            ViewData["Title"] = "Muayene Notu";
            return View(vm);
        }

        return SonucuGoster(await _randevular.MuayeneNotuYazAsync(User, id, vm.Not),
            "Muayene notu kaydedildi, randevu tamamlandı.", id);
    }

    // ---------- Admin: sil ----------

    // GET /Randevu/Sil/5 → onay sayfası
    [Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Sil(int id)
    {
        var randevu = await DetayliBulAsync(id);
        if (randevu is null)
            return NotFound();

        ViewData["Title"] = "Randevu Sil";
        return View(randevu);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> SilOnay(int id)
    {
        var sonuc = await _randevular.SilAsync(User, id);
        if (sonuc.Bulunamadi)
            return NotFound();

        TempData["Mesaj"] = "Randevu silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Yardımcılar ----------

    // Servisin cevabını sayfaya çevirir: bulunamadı → 404, yetki yok → 403, kural hatası → kırmızı mesaj.
    private IActionResult SonucuGoster(Sonuc<Randevu> sonuc, string basariMesaji, int id)
    {
        if (sonuc.Bulunamadi)
            return NotFound();
        if (sonuc.Yasak)
            return Forbid();

        if (sonuc.Basarili)
            TempData["Mesaj"] = basariMesaji;
        else
            TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Detay), new { id });
    }

    private Task<Randevu?> DetayliBulAsync(int id) =>
        _db.KullanicininRandevulari(User)
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .FirstOrDefaultAsync(r => r.Id == id);

    // Seçim kutuları: üyenin kendi hayvanları, tüm hizmetler, hekimler (verdikleri hizmetlerle).
    private async Task ListeleriDoldurAsync(RandevuFormVM vm)
    {
        vm.Hayvanlar = await _db.KullanicininHayvanlari(User).OrderBy(h => h.Ad).ToListAsync();
        vm.Hizmetler = await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        vm.Hekimler = await _db.Veterinerler.Include(v => v.Hizmetler).OrderBy(v => v.AdSoyad).ToListAsync();
    }
}
