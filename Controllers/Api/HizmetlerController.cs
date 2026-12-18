using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;

namespace VetKlinik.Controllers.Api;

[ApiController]
[Route("api/hizmetler")]
public class HizmetlerController : ControllerBase
{
    private readonly VetKlinikContext _db;

    public HizmetlerController(VetKlinikContext db)
    {
        _db = db;
    }

    // GET /api/hizmetler?enFazlaSure=60
    [HttpGet]
    public async Task<ActionResult<List<HizmetDto>>> Liste(int? enFazlaSure)
    {
        var sorgu = _db.Hizmetler.AsQueryable();
        if (enFazlaSure is not null)
            sorgu = sorgu.Where(h => h.SureDakika <= enFazlaSure);

        var hizmetler = await sorgu.OrderBy(h => h.Id).ToListAsync();
        return hizmetler.Select(HizmetDto.Olustur).ToList();
    }
}
