using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

public class HomeController : Controller
{
    private readonly VetKlinikContext _db;

    // Context'i DI verir (Program.cs'teki AddDbContext).
    public HomeController(VetKlinikContext db)
    {
        _db = db;
    }

    // GET /
    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Ana Sayfa";

        var vm = new AnaSayfaVM
        {
            Klinik = await _db.Klinikler.FirstOrDefaultAsync(),
            Hizmetler = await _db.Hizmetler.OrderBy(h => h.Id).ToListAsync(),

            // Include: hekimleri uzmanlık alanlarıyla birlikte tek sorguda getirir.
            Veterinerler = await _db.Veterinerler
                .Include(v => v.UzmanlikAlanlari)
                .OrderBy(v => v.Id)
                .ToListAsync()
        };

        return View(vm);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
