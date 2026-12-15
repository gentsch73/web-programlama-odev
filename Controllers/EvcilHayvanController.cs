using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

// Üye kendi hayvanlarını yönetir; admin hepsini görür.
[Authorize(Roles = $"{Roller.Admin},{Roller.Uye}")]
public class EvcilHayvanController : Controller
{
    private readonly VetKlinikContext _db;
    private readonly UserManager<Kullanici> _kullanicilar;

    public EvcilHayvanController(VetKlinikContext db, UserManager<Kullanici> kullanicilar)
    {
        _db = db;
        _kullanicilar = kullanicilar;
    }

    // Yetki kontrolünün tek yeri: admin hepsini, üye sadece kendi hayvanlarını görür.
    // Başkasının hayvanının id'si yazılırsa sorgu boş döner → 404.
    // (403 yerine 404: o id'de bir hayvan olduğu bile belli olmasın.)
    private IQueryable<EvcilHayvan> ErisilebilirHayvanlar()
    {
        if (User.IsInRole(Roller.Admin))
            return _db.EvcilHayvanlar;

        var benimId = _kullanicilar.GetUserId(User);
        return _db.EvcilHayvanlar.Where(h => h.SahipId == benimId);
    }

    // GET /EvcilHayvan
    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = User.IsInRole(Roller.Admin) ? "Evcil Hayvanlar" : "Hayvanlarım";
        var hayvanlar = await ErisilebilirHayvanlar()
            .Include(h => h.Sahip)
            .OrderBy(h => h.Ad)
            .ToListAsync();
        return View(hayvanlar);
    }

    // GET /EvcilHayvan/Detay/5
    public async Task<IActionResult> Detay(int id)
    {
        var hayvan = await ErisilebilirHayvanlar()
            .Include(h => h.Sahip)
            .FirstOrDefaultAsync(h => h.Id == id);

        if (hayvan is null)
            return NotFound();

        ViewData["Title"] = hayvan.Ad;
        return View(hayvan);
    }

    // Hayvanı sadece üye kendi adına ekler.
    [Authorize(Roles = Roller.Uye)]
    public IActionResult Ekle()
    {
        ViewData["Title"] = "Hayvan Ekle";
        return View(new EvcilHayvanFormVM());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Ekle(EvcilHayvanFormVM vm)
    {
        ViewData["Title"] = "Hayvan Ekle";
        TarihKontrolu(vm);

        if (!ModelState.IsValid)
            return View(vm);

        var hayvan = new EvcilHayvan
        {
            SahipId = _kullanicilar.GetUserId(User)!   // sahip = giriş yapan kişi
        };
        FormdanAktar(vm, hayvan);

        _db.EvcilHayvanlar.Add(hayvan);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = $"{hayvan.Ad} eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET /EvcilHayvan/Duzenle/5
    public async Task<IActionResult> Duzenle(int id)
    {
        var hayvan = await ErisilebilirHayvanlar().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null)
            return NotFound();

        ViewData["Title"] = "Hayvan Düzenle";
        return View(new EvcilHayvanFormVM
        {
            Id = hayvan.Id,
            Ad = hayvan.Ad,
            Tur = hayvan.Tur,
            Irk = hayvan.Irk,
            DogumTarihi = hayvan.DogumTarihi,
            Kilo = hayvan.Kilo
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, EvcilHayvanFormVM vm)
    {
        if (id != vm.Id)
            return NotFound();

        ViewData["Title"] = "Hayvan Düzenle";
        TarihKontrolu(vm);

        if (!ModelState.IsValid)
            return View(vm);

        // POST'ta da yetki kontrolü şart: form elle gönderilebilir.
        var hayvan = await ErisilebilirHayvanlar().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null)
            return NotFound();

        FormdanAktar(vm, hayvan);   // SahipId değişmez
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = $"{hayvan.Ad} güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET /EvcilHayvan/Sil/5 → onay sayfası
    public async Task<IActionResult> Sil(int id)
    {
        var hayvan = await ErisilebilirHayvanlar().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null)
            return NotFound();

        ViewData["Title"] = "Hayvan Sil";
        return View(hayvan);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var hayvan = await ErisilebilirHayvanlar().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null)
            return NotFound();

        // Randevu geçmişi kaybolmasın (DbContext'te Restrict).
        if (await _db.Randevular.AnyAsync(r => r.EvcilHayvanId == id))
        {
            TempData["Hata"] = $"{hayvan.Ad} için randevu kaydı var, silinemez.";
            return RedirectToAction(nameof(Index));
        }

        // Aşı kayıtları da silinir (cascade).
        _db.EvcilHayvanlar.Remove(hayvan);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = $"{hayvan.Ad} silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Doğum tarihi gelecekte olamaz, 50 yıldan eski olamaz.
    private void TarihKontrolu(EvcilHayvanFormVM vm)
    {
        if (vm.DogumTarihi is not { } tarih)
            return;   // boşsa Required zaten hata verdi

        var bugun = DateOnly.FromDateTime(DateTime.Today);
        if (tarih > bugun)
            ModelState.AddModelError(nameof(vm.DogumTarihi), "Doğum tarihi gelecekte olamaz.");
        else if (tarih < bugun.AddYears(-50))
            ModelState.AddModelError(nameof(vm.DogumTarihi), "Doğum tarihi 50 yıldan eski olamaz.");
    }

    // Form alanlarını entity'ye kopyalar. Doğrulamadan geçtiği için ! güvenli.
    private static void FormdanAktar(EvcilHayvanFormVM vm, EvcilHayvan hayvan)
    {
        hayvan.Ad = vm.Ad.Trim();
        hayvan.Tur = vm.Tur!.Value;
        hayvan.Irk = vm.Irk.Trim();
        hayvan.DogumTarihi = vm.DogumTarihi!.Value;
        hayvan.Kilo = vm.Kilo!.Value;
    }
}
