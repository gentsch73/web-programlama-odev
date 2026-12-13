using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

// Hekimlerin haftalık çalışma saatleri. Düzenleme yok: yanlış aralık silinip yeniden eklenir.
[Authorize(Roles = Roller.Admin)]
public class MusaitlikController : Controller
{
    private readonly VetKlinikContext _db;

    public MusaitlikController(VetKlinikContext db)
    {
        _db = db;
    }

    // GET /Musaitlik/Hekim/3 → 3 numaralı hekimin saatleri
    public async Task<IActionResult> Hekim(int id)
    {
        var vm = new MusaitlikVM { VeterinerId = id };
        if (!await SayfayiDoldur(vm))
            return NotFound();

        ViewData["Title"] = "Çalışma Saatleri";
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(MusaitlikVM vm)
    {
        if (!await SayfayiDoldur(vm))
            return NotFound();

        // Saatler boş değilse iş kurallarına bak.
        if (ModelState.IsValid)
            KurallariKontrolEt(vm);

        if (!ModelState.IsValid)
        {
            ViewData["Title"] = "Çalışma Saatleri";
            return View("Hekim", vm);
        }

        var yeni = new Musaitlik
        {
            VeterinerId = vm.VeterinerId,
            Gun = vm.Gun,
            BaslangicSaati = vm.BaslangicSaati!.Value,
            BitisSaati = vm.BitisSaati!.Value
        };
        _db.Musaitlikler.Add(yeni);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = $"{Gunler.Ad(yeni.Gun)} {yeni.BaslangicSaati:HH:mm}-{yeni.BitisSaati:HH:mm} eklendi.";
        return RedirectToAction(nameof(Hekim), new { id = vm.VeterinerId });
    }

    // POST /Musaitlik/Sil/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var m = await _db.Musaitlikler.FindAsync(id);
        if (m is null)
            return NotFound();

        _db.Musaitlikler.Remove(m);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = $"{Gunler.Ad(m.Gun)} {m.BaslangicSaati:HH:mm}-{m.BitisSaati:HH:mm} silindi.";
        return RedirectToAction(nameof(Hekim), new { id = m.VeterinerId });
    }

    // Bitiş başlangıçtan sonra mı, klinik saatleri içinde mi, başka aralıkla çakışıyor mu?
    private void KurallariKontrolEt(MusaitlikVM vm)
    {
        var bas = vm.BaslangicSaati!.Value;
        var bit = vm.BitisSaati!.Value;

        if (bit <= bas)
        {
            ModelState.AddModelError(nameof(vm.BitisSaati), "Bitiş saati başlangıçtan sonra olmalı.");
            return;
        }

        var k = vm.Klinik;
        if (k is not null && (bas < k.AcilisSaati || bit > k.KapanisSaati))
            ModelState.AddModelError("", $"Saatler klinik çalışma saatleri ({k.AcilisSaati:HH:mm}-{k.KapanisSaati:HH:mm}) içinde olmalı.");

        // İki aralık çakışır: biri, diğeri bitmeden başlıyorsa (bas < m.Bitis && m.Baslangic < bit).
        // 09-13 ile 13-17 çakışmaz, çünkü biri bitince öbürü başlıyor.
        var cakisan = vm.Mevcutlar.FirstOrDefault(m =>
            m.Gun == vm.Gun && bas < m.BitisSaati && m.BaslangicSaati < bit);

        if (cakisan is not null)
            ModelState.AddModelError("", $"{Gunler.Ad(cakisan.Gun)} {cakisan.BaslangicSaati:HH:mm}-{cakisan.BitisSaati:HH:mm} aralığıyla çakışıyor.");
    }

    // Hekim adı, mevcut aralıklar ve klinik saatleri. Hekim yoksa false döner.
    private async Task<bool> SayfayiDoldur(MusaitlikVM vm)
    {
        var hekim = await _db.Veterinerler
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == vm.VeterinerId);

        if (hekim is null)
            return false;

        vm.HekimAdi = hekim.AdSoyad;
        vm.Mevcutlar = hekim.Musaitlikler
            .OrderBy(m => Gunler.Sira(m.Gun))
            .ThenBy(m => m.BaslangicSaati)
            .ToList();
        vm.Klinik = await _db.Klinikler.FirstOrDefaultAsync();
        return true;
    }
}
