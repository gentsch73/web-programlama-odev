using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Servisler;

namespace VetKlinik.Controllers.Api;

// Giriş gerekir (çerez ya da API anahtarı). Herkes sadece görebildiği hayvanları alır (Erisim.cs).
[ApiController]
[Route("api/hayvanlar")]
[Authorize(AuthenticationSchemes = ApiAnahtari.CerezYaDaAnahtar)]
public class HayvanlarController : ControllerBase
{
    private readonly VetKlinikContext _db;
    private readonly AsiServisi _asilar;

    public HayvanlarController(VetKlinikContext db, AsiServisi asilar)
    {
        _db = db;
        _asilar = asilar;
    }

    // GET /api/hayvanlar
    [HttpGet]
    public async Task<ActionResult<List<HayvanDto>>> Liste()
    {
        var hayvanlar = await _db.KullanicininHayvanlari(User).OrderBy(h => h.Ad).ToListAsync();
        return hayvanlar.Select(HayvanDto.Olustur).ToList();
    }

    // GET /api/hayvanlar/3 — başkasının hayvanıysa 404
    [HttpGet("{id:int}")]
    public async Task<ActionResult<HayvanDto>> Getir(int id)
    {
        var hayvan = await _db.KullanicininHayvanlari(User).FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null)
            return NotFound(new HataDto("Hayvan bulunamadı."));
        return HayvanDto.Olustur(hayvan);
    }

    // GET /api/hayvanlar/3/asilar — aşı geçmişi ve yaklaşan/geciken dozlar
    [HttpGet("{id:int}/asilar")]
    public async Task<ActionResult<AsiTakvimiDto>> Asilar(int id)
    {
        var sonuc = await _asilar.TakvimAsync(User, id);
        if (sonuc.Bulunamadi)
            return NotFound(new HataDto(sonuc.Hata!));
        return AsiTakvimiDto.Olustur(sonuc.Deger!);
    }
}
