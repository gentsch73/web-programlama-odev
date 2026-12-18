using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Servisler;

namespace VetKlinik.Controllers.Api;

[ApiController]
[Route("api/raporlar")]
[Authorize(AuthenticationSchemes = ApiAnahtari.CerezYaDaAnahtar, Roles = Roller.Admin)]
public class RaporlarController : ControllerBase
{
    private readonly VetKlinikContext _db;

    public RaporlarController(VetKlinikContext db)
    {
        _db = db;
    }

    // GET /api/raporlar/hizmetler?baslangic=2026-12-01&bitis=2026-12-31
    [HttpGet("hizmetler")]
    public async Task<ActionResult<List<HizmetRaporuDto>>> Hizmetler(DateOnly? baslangic, DateOnly? bitis)
    {
        if (baslangic is not null && bitis is not null && bitis < baslangic)
            return BadRequest(new HataDto("Bitiş tarihi başlangıçtan önce olamaz."));

        return await HizmetRaporu.HesaplaAsync(_db, baslangic, bitis);
    }
}
