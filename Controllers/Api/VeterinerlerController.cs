using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Servisler;

namespace VetKlinik.Controllers.Api;

// Herkese açık bilgiler (ana sayfadakiler gibi): giriş gerekmez.
// [ApiController]: hatalı girdiye otomatik 400, [FromQuery]/[FromBody] çıkarımı.
[ApiController]
[Route("api/veterinerler")]
public class VeterinerlerController : ControllerBase
{
    private readonly VetKlinikContext _db;
    private readonly RandevuServisi _randevular;

    public VeterinerlerController(VetKlinikContext db, RandevuServisi randevular)
    {
        _db = db;
        _randevular = randevular;
    }

    // GET /api/veterinerler?uzmanlikId=3&hizmetId=1
    [HttpGet]
    public async Task<ActionResult<List<VeterinerDto>>> Liste(int? uzmanlikId, int? hizmetId)
    {
        // Filtreler LINQ ile sorguya eklenir; SQL'de WHERE olur.
        var sorgu = _db.Veterinerler
            .Include(v => v.UzmanlikAlanlari)
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .AsQueryable();

        if (uzmanlikId is not null)
            sorgu = sorgu.Where(v => v.UzmanlikAlanlari.Any(u => u.Id == uzmanlikId));
        if (hizmetId is not null)
            sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId));

        var hekimler = await sorgu.OrderBy(v => v.AdSoyad).ToListAsync();
        return hekimler.Select(VeterinerDto.Olustur).ToList();
    }

    // GET /api/veterinerler/2
    [HttpGet("{id:int}")]
    public async Task<ActionResult<VeterinerDto>> Getir(int id)
    {
        var hekim = await _db.Veterinerler
            .Include(v => v.UzmanlikAlanlari)
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (hekim is null)
            return NotFound(new HataDto("Hekim bulunamadı."));
        return VeterinerDto.Olustur(hekim);
    }

    // GET /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-21
    // O gün o hizmeti verebilecek hekimler ve boş başlangıç saatleri (hizmet süresi hesaba katılır).
    [HttpGet("uygun")]
    public async Task<ActionResult<List<UygunHekimDto>>> Uygun(int? hizmetId, DateOnly? tarih)
    {
        if (hizmetId is null || tarih is null)
            return BadRequest(new HataDto("hizmetId ve tarih (yyyy-AA-gg) zorunludur."));

        var sonuc = await _randevular.UygunSaatlerAsync(hizmetId.Value, tarih.Value);
        if (!sonuc.Basarili)
            return BadRequest(new HataDto(sonuc.Hata!));

        return sonuc.Deger!.Select(UygunHekimDto.Olustur).ToList();
    }
}
