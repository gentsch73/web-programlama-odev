using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

// Uygulama açılırken bir kez çalışır.
public static class BaslangicVerisi
{
    public static async Task YukleAsync(IServiceProvider servisler, IConfiguration ayarlar)
    {
        // Context Scoped bir servis; request dışında kullanmak için kendi scope'umuzu açıyoruz.
        using var scope = servisler.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<VetKlinikContext>();
        var rolYonetici = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var kullaniciYonetici = scope.ServiceProvider.GetRequiredService<UserManager<Kullanici>>();

        // Bekleyen migration'ları uygular (Update-Database'in koddan hâli).
        // Projeyi indiren kişi "dotnet run" deyince veritabanı kendiliğinden kurulur.
        await db.Database.MigrateAsync();

        // Üç rol: yoksa oluştur.
        foreach (var rol in new[] { Roller.Admin, Roller.Veteriner, Roller.Uye })
        {
            if (!await rolYonetici.RoleExistsAsync(rol))
                await rolYonetici.CreateAsync(new IdentityRole(rol));
        }

        // Admin hesabı appsettings.json'daki "Admin" bölümünden gelir.
        var adminEposta = ayarlar["Admin:Eposta"]!;
        var adminSifre = ayarlar["Admin:Sifre"]!;

        if (await kullaniciYonetici.FindByEmailAsync(adminEposta) is null)
        {
            var admin = new Kullanici
            {
                UserName = adminEposta,
                Email = adminEposta,
                EmailConfirmed = true,
                AdSoyad = "Yönetici"
            };
            var sonuc = await kullaniciYonetici.CreateAsync(admin, adminSifre);
            if (sonuc.Succeeded)
                await kullaniciYonetici.AddToRoleAsync(admin, Roller.Admin);
        }
    }
}
