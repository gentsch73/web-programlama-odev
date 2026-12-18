using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Servisler;

// Hizmet bazında randevu sayısı ve gelir. API ve admin paneli kullanır.
public static class HizmetRaporu
{
    public static async Task<List<HizmetRaporuDto>> HesaplaAsync(VetKlinikContext db, DateOnly? baslangic, DateOnly? bitis)
    {
        // Reddedilen ve iptal edilen randevular sayılmaz.
        var sorgu = db.Randevular.Where(r => r.Durum != RandevuDurumu.Reddedildi && r.Durum != RandevuDurumu.IptalEdildi);
        if (baslangic is not null)
        {
            var bas = baslangic.Value.ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.BaslangicZamani >= bas);
        }
        if (bitis is not null)
        {
            var son = bitis.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.BaslangicZamani < son);
        }

        // SQLite decimal toplamayı SQL'de yapamıyor; sadece gereken sütunlar çekilir, gruplama bellekte.
        var satirlar = await sorgu.Select(r => new { r.HizmetId, r.Durum, r.Ucret }).ToListAsync();
        var hizmetler = await db.Hizmetler.OrderBy(h => h.Id).ToListAsync();

        // Hiç randevusu olmayan hizmet de 0 ile listede görünsün (sol birleştirme gibi).
        var gruplar = satirlar.GroupBy(s => s.HizmetId).ToDictionary(g => g.Key);
        return hizmetler
            .Select(h =>
            {
                var g = gruplar.GetValueOrDefault(h.Id);
                var tamamlanan = g?.Where(s => s.Durum == RandevuDurumu.Tamamlandi).ToList() ?? [];
                return new HizmetRaporuDto(h.Id, h.Ad, g?.Count() ?? 0, tamamlanan.Count, tamamlanan.Sum(s => s.Ucret));
            })
            .OrderByDescending(r => r.Gelir).ThenByDescending(r => r.RandevuSayisi)
            .ToList();
    }
}
