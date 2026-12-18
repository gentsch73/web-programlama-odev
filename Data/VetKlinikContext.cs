using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

// Veritabanına açılan tek kapı. Her DbSet bir tablodur.
// IdentityDbContext kullanıcı, rol ve giriş tablolarını (AspNetUsers...) da ekler.
public class VetKlinikContext : IdentityDbContext<Kullanici>
{
    public VetKlinikContext(DbContextOptions<VetKlinikContext> options) : base(options) { }

    public DbSet<Klinik> Klinikler { get; set; }
    public DbSet<Hizmet> Hizmetler { get; set; }
    public DbSet<UzmanlikAlani> UzmanlikAlanlari { get; set; }
    public DbSet<Veteriner> Veterinerler { get; set; }
    public DbSet<Musaitlik> Musaitlikler { get; set; }
    public DbSet<EvcilHayvan> EvcilHayvanlar { get; set; }
    public DbSet<AsiKaydi> AsiKayitlari { get; set; }
    public DbSet<Randevu> Randevular { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Identity tablolarının ayarları; silinirse giriş tabloları bozulur.
        base.OnModelCreating(modelBuilder);

        // Randevusu olan hayvan, hekim ya da hizmet silinemesin (geçmiş kaybolmasın).
        modelBuilder.Entity<Randevu>()
            .HasOne(r => r.EvcilHayvan).WithMany(h => h.Randevular)
            .HasForeignKey(r => r.EvcilHayvanId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Randevu>()
            .HasOne(r => r.Veteriner).WithMany(v => v.Randevular)
            .HasForeignKey(r => r.VeterinerId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Randevu>()
            .HasOne(r => r.Hizmet).WithMany()
            .HasForeignKey(r => r.HizmetId).OnDelete(DeleteBehavior.Restrict);

        // Bire-bir: bir hesap en fazla bir hekime bağlanır (unique index).
        // Hesap silinirse hekim kaydı kalır, bağ boşalır.
        modelBuilder.Entity<Veteriner>()
            .HasOne(v => v.Kullanici).WithOne()
            .HasForeignKey<Veteriner>(v => v.KullaniciId)
            .OnDelete(DeleteBehavior.SetNull);

        // Anahtar özetiyle kullanıcı aranır; aynı özet iki kişide olamaz.
        modelBuilder.Entity<Kullanici>()
            .HasIndex(k => k.ApiAnahtariOzeti).IsUnique();

        BaslangicVerisiEkle(modelBuilder);
    }

    // Seed: veritabanı ilk kurulduğunda boş kalmasın. Id'leri biz veriyoruz.
    private static void BaslangicVerisiEkle(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Klinik>().HasData(new Klinik
        {
            Id = 1,
            Ad = "Pati Veteriner Kliniği",
            Adres = "Serdivan / Sakarya",
            Telefon = "0264 000 00 00",
            AcilisSaati = new TimeOnly(9, 0),
            KapanisSaati = new TimeOnly(18, 0)
        });

        modelBuilder.Entity<Hizmet>().HasData(
            new Hizmet { Id = 1, Ad = "Genel Muayene", SureDakika = 30, Ucret = 500, Aciklama = "Genel sağlık kontrolü" },
            new Hizmet { Id = 2, Ad = "Aşı Uygulaması", SureDakika = 15, Ucret = 350, Aciklama = "Karma, kuduz, iç-dış parazit aşıları" },
            new Hizmet { Id = 3, Ad = "Kısırlaştırma", SureDakika = 120, Ucret = 4000, Aciklama = "Cerrahi operasyon" },
            new Hizmet { Id = 4, Ad = "Diş Temizliği", SureDakika = 60, Ucret = 1500, Aciklama = "Diş taşı temizliği" },
            new Hizmet { Id = 5, Ad = "Tıraş ve Bakım", SureDakika = 90, Ucret = 800, Aciklama = "Tüy kesimi, banyo, tırnak bakımı" });

        modelBuilder.Entity<UzmanlikAlani>().HasData(
            new UzmanlikAlani { Id = 1, Ad = "Küçük Hayvan" },
            new UzmanlikAlani { Id = 2, Ad = "Egzotik Hayvan" },
            new UzmanlikAlani { Id = 3, Ad = "Cerrahi" },
            new UzmanlikAlani { Id = 4, Ad = "Dermatoloji" });

        modelBuilder.Entity<Veteriner>().HasData(
            new Veteriner { Id = 1, AdSoyad = "Ayşe Yılmaz" },
            new Veteriner { Id = 2, AdSoyad = "Mehmet Kaya" },
            new Veteriner { Id = 3, AdSoyad = "Zeynep Demir" });

        // Çoka-çok ara tablolarının seed'i: sınıfları olmadığı için anonim nesneyle.
        modelBuilder.Entity<Veteriner>()
            .HasMany(v => v.Hizmetler).WithMany(h => h.Veterinerler)
            .UsingEntity(j => j.HasData(
                new { VeterinerlerId = 1, HizmetlerId = 1 },
                new { VeterinerlerId = 1, HizmetlerId = 2 },
                new { VeterinerlerId = 1, HizmetlerId = 5 },
                new { VeterinerlerId = 2, HizmetlerId = 1 },
                new { VeterinerlerId = 2, HizmetlerId = 3 },
                new { VeterinerlerId = 2, HizmetlerId = 4 },
                new { VeterinerlerId = 3, HizmetlerId = 1 },
                new { VeterinerlerId = 3, HizmetlerId = 2 }));

        modelBuilder.Entity<Veteriner>()
            .HasMany(v => v.UzmanlikAlanlari).WithMany(u => u.Veterinerler)
            .UsingEntity(j => j.HasData(
                new { VeterinerlerId = 1, UzmanlikAlanlariId = 1 },
                new { VeterinerlerId = 1, UzmanlikAlanlariId = 4 },
                new { VeterinerlerId = 2, UzmanlikAlanlariId = 1 },
                new { VeterinerlerId = 2, UzmanlikAlanlariId = 3 },
                new { VeterinerlerId = 3, UzmanlikAlanlariId = 2 }));

        // Haftalık müsaitlikler.
        var dokuz = new TimeOnly(9, 0);
        var on = new TimeOnly(10, 0);
        var onUc = new TimeOnly(13, 0);
        var onDort = new TimeOnly(14, 0);
        var onYedi = new TimeOnly(17, 0);
        var onSekiz = new TimeOnly(18, 0);

        modelBuilder.Entity<Musaitlik>().HasData(
            // Ayşe Yılmaz: hafta içi her gün 09-17
            new Musaitlik { Id = 1, VeterinerId = 1, Gun = DayOfWeek.Monday, BaslangicSaati = dokuz, BitisSaati = onYedi },
            new Musaitlik { Id = 2, VeterinerId = 1, Gun = DayOfWeek.Tuesday, BaslangicSaati = dokuz, BitisSaati = onYedi },
            new Musaitlik { Id = 3, VeterinerId = 1, Gun = DayOfWeek.Wednesday, BaslangicSaati = dokuz, BitisSaati = onYedi },
            new Musaitlik { Id = 4, VeterinerId = 1, Gun = DayOfWeek.Thursday, BaslangicSaati = dokuz, BitisSaati = onYedi },
            new Musaitlik { Id = 5, VeterinerId = 1, Gun = DayOfWeek.Friday, BaslangicSaati = dokuz, BitisSaati = onYedi },
            // Mehmet Kaya: pazartesi, çarşamba, cuma 10-18
            new Musaitlik { Id = 6, VeterinerId = 2, Gun = DayOfWeek.Monday, BaslangicSaati = on, BitisSaati = onSekiz },
            new Musaitlik { Id = 7, VeterinerId = 2, Gun = DayOfWeek.Wednesday, BaslangicSaati = on, BitisSaati = onSekiz },
            new Musaitlik { Id = 8, VeterinerId = 2, Gun = DayOfWeek.Friday, BaslangicSaati = on, BitisSaati = onSekiz },
            // Zeynep Demir: salı, perşembe 09-13 ve cumartesi 10-14
            new Musaitlik { Id = 9, VeterinerId = 3, Gun = DayOfWeek.Tuesday, BaslangicSaati = dokuz, BitisSaati = onUc },
            new Musaitlik { Id = 10, VeterinerId = 3, Gun = DayOfWeek.Thursday, BaslangicSaati = dokuz, BitisSaati = onUc },
            new Musaitlik { Id = 11, VeterinerId = 3, Gun = DayOfWeek.Saturday, BaslangicSaati = on, BitisSaati = onDort });
    }
}
