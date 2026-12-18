using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Servisler;

namespace VetKlinik.Controllers.Api;

// Randevu API'si. Kurallar MVC ile aynı servisten (RandevuServisi) gelir.
// Not: çerezle gelen POST'lara başka site form gönderemez; Identity çerezi SameSite=Lax.
[ApiController]
[Route("api/randevular")]
[Authorize(AuthenticationSchemes = ApiAnahtari.CerezYaDaAnahtar)]
public class RandevularController : ControllerBase
{
    private readonly VetKlinikContext _db;
    private readonly RandevuServisi _randevular;

    public RandevularController(VetKlinikContext db, RandevuServisi randevular)
    {
        _db = db;
        _randevular = randevular;
    }

    // GET /api/randevular?durum=Bekliyor&baslangic=2026-12-01&bitis=2026-12-31&hayvanId=3
    [HttpGet]
    public async Task<ActionResult<List<RandevuDto>>> Liste(RandevuDurumu? durum, DateOnly? baslangic,
        DateOnly? bitis, int? hayvanId)
    {
        var sorgu = _db.KullanicininRandevulari(User);

        if (durum is not null)
            sorgu = sorgu.Where(r => r.Durum == durum);
        if (baslangic is not null)
        {
            var bas = baslangic.Value.ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.BaslangicZamani >= bas);
        }
        if (bitis is not null)
        {
            var son = bitis.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);   // bitiş günü dahil
            sorgu = sorgu.Where(r => r.BaslangicZamani < son);
        }
        if (hayvanId is not null)
            sorgu = sorgu.Where(r => r.EvcilHayvanId == hayvanId);

        var randevular = await sorgu
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .OrderBy(r => r.BaslangicZamani)
            .ToListAsync();
        return randevular.Select(RandevuDto.Olustur).ToList();
    }

    // GET /api/randevular/7
    [HttpGet("{id:int}")]
    public async Task<ActionResult<RandevuDto>> Getir(int id)
    {
        var randevu = await _db.KullanicininRandevulari(User)
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (randevu is null)
            return NotFound(new HataDto("Randevu bulunamadı."));
        return RandevuDto.Olustur(randevu);
    }

    // POST /api/randevular → 201 + Location başlığı; kural hatası → 400 (neden ve boş saat önerisiyle)
    [HttpPost]
    public async Task<ActionResult<RandevuDto>> Olustur(RandevuOlusturDto girdi)
    {
        var sonuc = await _randevular.OlusturAsync(User, girdi.Istek());
        if (sonuc.Yasak)
            return StatusCode(StatusCodes.Status403Forbidden, new HataDto(sonuc.Hata!));
        if (!sonuc.Basarili)
            return BadRequest(new HataDto(sonuc.Hata!));

        var randevu = sonuc.Deger!;
        return CreatedAtAction(nameof(Getir), new { id = randevu.Id }, RandevuDto.Olustur(randevu));
    }

    // POST /api/randevular/7/iptal
    [HttpPost("{id:int}/iptal")]
    public async Task<ActionResult<RandevuDto>> Iptal(int id)
    {
        var sonuc = await _randevular.IptalEtAsync(User, id);
        if (sonuc.Bulunamadi)
            return NotFound(new HataDto(sonuc.Hata!));
        if (sonuc.Yasak)
            return StatusCode(StatusCodes.Status403Forbidden, new HataDto(sonuc.Hata!));
        if (!sonuc.Basarili)
            return BadRequest(new HataDto(sonuc.Hata!));
        return RandevuDto.Olustur(sonuc.Deger!);
    }
}
