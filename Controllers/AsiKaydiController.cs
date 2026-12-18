using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Servisler;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

// Aşı kartı ve aşı kayıtları. Üye kendi hayvanı, hekim baktığı hayvan, admin hepsi için.
// Hangi hayvana erişilebildiği Servisler/Erisim.cs'te belirlenir.
[Authorize]
public class AsiKaydiController : Controller
{
    private readonly VetKlinikContext _db;
    private readonly AsiServisi _asilar;

    public AsiKaydiController(VetKlinikContext db, AsiServisi asilar)
    {
        _db = db;
        _asilar = asilar;
    }

    // Kayıt, ancak hayvanına erişilebiliyorsa bulunur.
    private Task<AsiKaydi?> KaydiBulAsync(int id)
    {
        var hayvanlar = _db.KullanicininHayvanlari(User);
        return _db.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id && hayvanlar.Any(h => h.Id == a.EvcilHayvanId));
    }

    // GET /AsiKaydi/Hayvan/5 → aşı kartı
    public async Task<IActionResult> Hayvan(int id)
    {
        var sonuc = await _asilar.TakvimAsync(User, id);
        if (!sonuc.Basarili)
            return NotFound();

        ViewData["Title"] = $"{sonuc.Deger!.Hayvan.Ad} - Aşı Kartı";
        return View(sonuc.Deger);
    }

    // GET /AsiKaydi/Ekle?hayvanId=5
    public async Task<IActionResult> Ekle(int hayvanId)
    {
        var hayvan = await _db.KullanicininHayvanlari(User).FirstOrDefaultAsync(h => h.Id == hayvanId);
        if (hayvan is null)
            return NotFound();

        ViewData["Title"] = "Aşı Ekle";
        return View(new AsiKaydiFormVM
        {
            EvcilHayvanId = hayvan.Id,
            HayvanAdi = hayvan.Ad,
            YapilmaTarihi = DateOnly.FromDateTime(DateTime.Today)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(AsiKaydiFormVM vm)
    {
        // Gizli alan değiştirilmiş olabilir: erişim yine kontrol edilir.
        var hayvan = await _db.KullanicininHayvanlari(User).FirstOrDefaultAsync(h => h.Id == vm.EvcilHayvanId);
        if (hayvan is null)
            return NotFound();

        var kayit = new AsiKaydi { EvcilHayvanId = hayvan.Id };
        if (!await KaydetAsync(vm, kayit, hayvan))
        {
            ViewData["Title"] = "Aşı Ekle";
            vm.HayvanAdi = hayvan.Ad;
            return View(vm);
        }

        TempData["Mesaj"] = $"{kayit.AsiAdi} aşısı eklendi.";
        return RedirectToAction(nameof(Hayvan), new { id = hayvan.Id });
    }

    // GET /AsiKaydi/Duzenle/7
    public async Task<IActionResult> Duzenle(int id)
    {
        var kayit = await KaydiBulAsync(id);
        if (kayit is null)
            return NotFound();

        ViewData["Title"] = "Aşı Düzenle";
        return View(new AsiKaydiFormVM
        {
            Id = kayit.Id,
            EvcilHayvanId = kayit.EvcilHayvanId,
            HayvanAdi = kayit.EvcilHayvan!.Ad,
            AsiAdi = kayit.AsiAdi,
            YapilmaTarihi = kayit.YapilmaTarihi,
            SonrakiDozTarihi = kayit.SonrakiDozTarihi
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, AsiKaydiFormVM vm)
    {
        var kayit = await KaydiBulAsync(id);
        if (kayit is null || id != vm.Id)
            return NotFound();

        // Hayvanı değiştirilemez: formdaki EvcilHayvanId dikkate alınmaz.
        if (!await KaydetAsync(vm, kayit, kayit.EvcilHayvan!))
        {
            ViewData["Title"] = "Aşı Düzenle";
            vm.HayvanAdi = kayit.EvcilHayvan!.Ad;
            return View(vm);
        }

        TempData["Mesaj"] = $"{kayit.AsiAdi} aşısı güncellendi.";
        return RedirectToAction(nameof(Hayvan), new { id = kayit.EvcilHayvanId });
    }

    // GET /AsiKaydi/Sil/7 → onay sayfası
    public async Task<IActionResult> Sil(int id)
    {
        var kayit = await KaydiBulAsync(id);
        if (kayit is null)
            return NotFound();

        ViewData["Title"] = "Aşı Sil";
        return View(kayit);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var kayit = await KaydiBulAsync(id);
        if (kayit is null)
            return NotFound();

        _db.AsiKayitlari.Remove(kayit);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = $"{kayit.AsiAdi} kaydı silindi.";
        return RedirectToAction(nameof(Hayvan), new { id = kayit.EvcilHayvanId });
    }

    // Formu kayda aktarır, kuralları (AsiServisi.Kontrol) uygular, uygunsa kaydeder.
    private async Task<bool> KaydetAsync(AsiKaydiFormVM vm, AsiKaydi kayit, EvcilHayvan hayvan)
    {
        if (!ModelState.IsValid)
            return false;

        kayit.AsiAdi = vm.AsiAdi.Trim();
        kayit.YapilmaTarihi = vm.YapilmaTarihi!.Value;
        kayit.SonrakiDozTarihi = vm.SonrakiDozTarihi;

        foreach (var (alan, mesaj) in AsiServisi.Kontrol(kayit, hayvan))
            ModelState.AddModelError(alan, mesaj);
        if (!ModelState.IsValid)
            return false;

        if (kayit.Id == 0)
            _db.AsiKayitlari.Add(kayit);
        await _db.SaveChangesAsync();
        return true;
    }
}
