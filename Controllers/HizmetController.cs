using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

// Hizmet ekleme, listeleme, düzenleme, silme. Sadece admin girebilir.
[Authorize(Roles = Roller.Admin)]
public class HizmetController : Controller
{
    private readonly VetKlinikContext _db;

    public HizmetController(VetKlinikContext db)
    {
        _db = db;
    }

    // GET /Hizmet
    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Hizmetler";
        var hizmetler = await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        return View(hizmetler);
    }

    // GET /Hizmet/Detay/5
    public async Task<IActionResult> Detay(int id)
    {
        // Hizmeti veren hekimler de lazım: Include ile aynı sorguda gelir.
        var hizmet = await _db.Hizmetler
            .Include(h => h.Veterinerler)
            .FirstOrDefaultAsync(h => h.Id == id);

        if (hizmet is null)
            return NotFound();

        ViewData["Title"] = hizmet.Ad;
        return View(hizmet);
    }

    // GET /Hizmet/Ekle
    public IActionResult Ekle()
    {
        ViewData["Title"] = "Hizmet Ekle";
        return View(new Hizmet { SureDakika = 30 });
    }

    // Bind: formdan sadece bu alanlar alınır (Veterinerler listesi dışarıdan doldurulamaz).
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle([Bind("Ad,Aciklama,SureDakika,Ucret")] Hizmet hizmet)
    {
        ViewData["Title"] = "Hizmet Ekle";
        await AyniAdKontrolu(hizmet);

        if (!ModelState.IsValid)
            return View(hizmet);

        _db.Hizmetler.Add(hizmet);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = $"\"{hizmet.Ad}\" eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET /Hizmet/Duzenle/5
    public async Task<IActionResult> Duzenle(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet is null)
            return NotFound();

        ViewData["Title"] = "Hizmet Düzenle";
        return View(hizmet);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, [Bind("Id,Ad,Aciklama,SureDakika,Ucret")] Hizmet hizmet)
    {
        // Adresteki id ile formdaki id aynı olmalı.
        if (id != hizmet.Id)
            return NotFound();

        ViewData["Title"] = "Hizmet Düzenle";
        await AyniAdKontrolu(hizmet);

        if (!ModelState.IsValid)
            return View(hizmet);

        // Kayıt bu arada silinmiş olabilir.
        if (!await _db.Hizmetler.AnyAsync(h => h.Id == id))
            return NotFound();

        // Update: nesneyi "değişti" diye işaretler, SaveChanges UPDATE sorgusu atar.
        _db.Hizmetler.Update(hizmet);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = $"\"{hizmet.Ad}\" güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET /Hizmet/Sil/5 → onay sayfası
    public async Task<IActionResult> Sil(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet is null)
            return NotFound();

        ViewData["Title"] = "Hizmet Sil";
        return View(hizmet);
    }

    // POST /Hizmet/Sil/5. Aynı imzalı iki metot olamayacağı için adı farklı.
    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet is null)
            return NotFound();

        // Randevusu olan hizmet silinmez (DbContext'te Restrict). Önce biz kontrol edip mesaj veriyoruz.
        if (await _db.Randevular.AnyAsync(r => r.HizmetId == id))
        {
            TempData["Hata"] = $"\"{hizmet.Ad}\" için alınmış randevular var, silinemez.";
            return RedirectToAction(nameof(Index));
        }

        _db.Hizmetler.Remove(hizmet);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = $"\"{hizmet.Ad}\" silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Aynı adla ikinci hizmet olmasın ("muayene" = "Muayene"). Düzenlemede kendisi hariç tutulur.
    private async Task AyniAdKontrolu(Hizmet hizmet)
    {
        var ad = hizmet.Ad?.Trim() ?? "";
        hizmet.Ad = ad;
        // Invariant: SQLite'ın lower()'ı gibi "I"yı "i" yapar (Türkçe kültür "ı" yapardı).
        var kucukAd = ad.ToLowerInvariant();

        // ToLower SQL'de lower() olur; karşılaştırma veritabanında yapılır.
        if (await _db.Hizmetler.AnyAsync(h => h.Ad.ToLower() == kucukAd && h.Id != hizmet.Id))
            ModelState.AddModelError(nameof(Hizmet.Ad), "Bu adla bir hizmet zaten var.");
    }
}
