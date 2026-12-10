using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

// Hekim ekleme, listeleme, düzenleme, silme. Sadece admin girebilir.
[Authorize(Roles = Roller.Admin)]
public class VeterinerController : Controller
{
    private readonly VetKlinikContext _db;

    public VeterinerController(VetKlinikContext db)
    {
        _db = db;
    }

    // GET /Veteriner
    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Veterinerler";
        var hekimler = await _db.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.UzmanlikAlanlari)
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();
        return View(hekimler);
    }

    // GET /Veteriner/Detay/5
    public async Task<IActionResult> Detay(int id)
    {
        var hekim = await _db.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.UzmanlikAlanlari)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (hekim is null)
            return NotFound();

        ViewData["Title"] = hekim.AdSoyad;
        return View(hekim);
    }

    // GET /Veteriner/Ekle
    public async Task<IActionResult> Ekle()
    {
        ViewData["Title"] = "Veteriner Ekle";
        var vm = new VeterinerFormVM();
        await SecenekleriDoldur(vm);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(VeterinerFormVM vm)
    {
        ViewData["Title"] = "Veteriner Ekle";
        SecimKontrolu(vm);

        if (!ModelState.IsValid)
        {
            // Form tekrar gösterilecek; checkbox listeleri postta gelmediği için yeniden doldur.
            await SecenekleriDoldur(vm);
            return View(vm);
        }

        var hekim = new Veteriner
        {
            AdSoyad = vm.AdSoyad.Trim(),
            Telefon = vm.Telefon?.Trim(),

            // Seçilen id'lere karşılık gelen kayıtlar. Olmayan id gönderilirse zaten gelmez.
            Hizmetler = await _db.Hizmetler.Where(h => vm.SeciliHizmetIdleri.Contains(h.Id)).ToListAsync(),
            UzmanlikAlanlari = await _db.UzmanlikAlanlari.Where(u => vm.SeciliUzmanlikIdleri.Contains(u.Id)).ToListAsync()
        };

        // Ara tablo (HizmetVeteriner) satırlarını EF kendisi ekler.
        _db.Veterinerler.Add(hekim);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = $"Vet. Hek. {hekim.AdSoyad} eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET /Veteriner/Duzenle/5
    public async Task<IActionResult> Duzenle(int id)
    {
        var hekim = await _db.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.UzmanlikAlanlari)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (hekim is null)
            return NotFound();

        ViewData["Title"] = "Veteriner Düzenle";

        // Entity → form modeli: mevcut seçimler işaretli gelsin.
        var vm = new VeterinerFormVM
        {
            Id = hekim.Id,
            AdSoyad = hekim.AdSoyad,
            Telefon = hekim.Telefon,
            SeciliHizmetIdleri = hekim.Hizmetler.Select(h => h.Id).ToList(),
            SeciliUzmanlikIdleri = hekim.UzmanlikAlanlari.Select(u => u.Id).ToList()
        };
        await SecenekleriDoldur(vm);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, VeterinerFormVM vm)
    {
        if (id != vm.Id)
            return NotFound();

        ViewData["Title"] = "Veteriner Düzenle";
        SecimKontrolu(vm);

        if (!ModelState.IsValid)
        {
            await SecenekleriDoldur(vm);
            return View(vm);
        }

        // Eski seçimleri bilmek için ilişkilerle birlikte yükle.
        var hekim = await _db.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.UzmanlikAlanlari)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (hekim is null)
            return NotFound();

        hekim.AdSoyad = vm.AdSoyad.Trim();
        hekim.Telefon = vm.Telefon?.Trim();

        // Listeyi boşaltıp yenisini koyuyoruz. EF eskiyle karşılaştırır:
        // çıkarılan bağların satırını siler, yenileri ekler.
        hekim.Hizmetler.Clear();
        hekim.Hizmetler.AddRange(await _db.Hizmetler.Where(h => vm.SeciliHizmetIdleri.Contains(h.Id)).ToListAsync());

        hekim.UzmanlikAlanlari.Clear();
        hekim.UzmanlikAlanlari.AddRange(await _db.UzmanlikAlanlari.Where(u => vm.SeciliUzmanlikIdleri.Contains(u.Id)).ToListAsync());

        await _db.SaveChangesAsync();

        TempData["Mesaj"] = $"Vet. Hek. {hekim.AdSoyad} güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET /Veteriner/Sil/5 → onay sayfası
    public async Task<IActionResult> Sil(int id)
    {
        var hekim = await _db.Veterinerler.FindAsync(id);
        if (hekim is null)
            return NotFound();

        ViewData["Title"] = "Veteriner Sil";
        return View(hekim);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var hekim = await _db.Veterinerler.FindAsync(id);
        if (hekim is null)
            return NotFound();

        // Randevusu olan hekim silinmez (DbContext'te Restrict).
        if (await _db.Randevular.AnyAsync(r => r.VeterinerId == id))
        {
            TempData["Hata"] = $"Vet. Hek. {hekim.AdSoyad} için alınmış randevular var, silinemez.";
            return RedirectToAction(nameof(Index));
        }

        // Müsaitlikleri ve ara tablo satırları da silinir (cascade).
        _db.Veterinerler.Remove(hekim);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = $"Vet. Hek. {hekim.AdSoyad} silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Hizmeti olmayan hekime randevu alınamaz; en az bir hizmet seçilmeli.
    private void SecimKontrolu(VeterinerFormVM vm)
    {
        if (vm.SeciliHizmetIdleri.Count == 0)
            ModelState.AddModelError(nameof(vm.SeciliHizmetIdleri), "En az bir hizmet seçin.");
    }

    // Checkbox'lar için tüm hizmet ve uzmanlıkları getirir.
    private async Task SecenekleriDoldur(VeterinerFormVM vm)
    {
        vm.TumHizmetler = await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        vm.TumUzmanliklar = await _db.UzmanlikAlanlari.OrderBy(u => u.Ad).ToListAsync();
    }
}
