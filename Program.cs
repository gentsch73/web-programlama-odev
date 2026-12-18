using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Mcp;
using VetKlinik.Models;
using VetKlinik.Servisler;

var builder = WebApplication.CreateBuilder(args);

// ---------- 1. Servis kayıtları (Build'den önce olmalı) ----------

// Model binding'in hazır İngilizce mesajlarını Türkçeleştir ("The field X must be a number." gibi).
builder.Services.AddControllersWithViews(o =>
{
    var m = o.ModelBindingMessageProvider;
    m.SetValueMustBeANumberAccessor(alan => $"{alan} alanına sayı girin.");
    m.SetAttemptedValueIsInvalidAccessor((deger, alan) => $"'{deger}' {alan} için geçerli değil.");
    m.SetValueMustNotBeNullAccessor(_ => "Bu alan boş bırakılamaz.");
    m.SetValueIsInvalidAccessor(deger => $"'{deger}' geçerli bir değer değil."); // örn. olmayan bir gün
});

// Türkçe harfler HTML'de &#x15F; gibi kodlanmasın, düz yazılsın.
builder.Services.AddSingleton(HtmlEncoder.Create(UnicodeRanges.All));

// DbContext'i DI'ya kaydet. Her request'e ayrı bir context verilir (Scoped).
builder.Services.AddDbContext<VetKlinikContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("VetKlinik")));

// Identity: kullanıcı, rol, parola özeti ve giriş çerezi.
builder.Services.AddIdentity<Kullanici, IdentityRole>(o =>
    {
        // Ödevdeki admin şifresi "sau" olduğu için kurallar gevşek.
        o.Password.RequiredLength = 3;
        o.Password.RequireDigit = false;
        o.Password.RequireLowercase = false;
        o.Password.RequireUppercase = false;
        o.Password.RequireNonAlphanumeric = false;
        o.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<VetKlinikContext>()
    .AddDefaultTokenProviders()
    .AddErrorDescriber<TurkceIdentityHatalari>(); // hata mesajları Türkçe

// Giriş yapmamış ya da yetkisi olmayan kullanıcı nereye yönlensin.
builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/Hesap/Giris";
    o.LogoutPath = "/Hesap/Cikis";
    o.AccessDeniedPath = "/Hesap/YetkisizErisim";

    // API istemcisi bir program: giriş sayfasına yönlendirmek yerine 401/403 kodu dönülür.
    o.Events.OnRedirectToLogin = c => SayfayaYaDaKoda(c, StatusCodes.Status401Unauthorized);
    o.Events.OnRedirectToAccessDenied = c => SayfayaYaDaKoda(c, StatusCodes.Status403Forbidden);
});

// İkinci giriş yolu: "Authorization: Bearer vk_..." (REST istemcisi ve MCP istemcisi için).
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, AnahtarDogrulayici>(ApiAnahtari.Sema, null)
    // REST API ikisini de kabul eder: başlıkta Bearer varsa anahtara, yoksa tarayıcı çerezine bakılır.
    .AddPolicyScheme(ApiAnahtari.CerezYaDaAnahtar, "Çerez ya da API anahtarı", o =>
        o.ForwardDefaultSelector = c =>
            c.Request.Headers.Authorization.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                ? ApiAnahtari.Sema
                : IdentityConstants.ApplicationScheme);

// Servis katmanı: iş kuralları burada; MVC, API ve MCP aynı sınıfları kullanır.
builder.Services.AddScoped<AsiServisi>();
builder.Services.AddScoped<RandevuServisi>();
builder.Services.AddScoped<FotografServisi>();

// MCP sunucusu: araçlar Mcp/VetKlinikAraclari.cs'te ve yukarıdaki servisleri kullanır.
// Araç, isteği yapan kullanıcıyı HttpContext'ten okur.
builder.Services.AddHttpContextAccessor();
builder.Services.AddMcpServer()
    .WithHttpTransport()   // varsayılan: durumsuz (stateless), her istek kendi başına
    .WithTools<VetKlinikAraclari>();

var app = builder.Build();

// Veritabanını kur, rolleri ve admini ekle.
await BaslangicVerisi.YukleAsync(app.Services, app.Configuration);

// ---------- 2. Middleware hattı (SIRA ÖNEMLİ) ----------

// Sayı ve tarih biçimi her makinede Türkçe olsun: "120,50" gibi.
var trTR = new CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(trTR),
    SupportedCultures = [trTR],
    SupportedUICultures = [trTR]
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

// MapStaticAssets sadece derlemede var olan dosyaları sunar.
// Kullanıcının sonradan yüklediği fotoğraflar (wwwroot/uploads) için bu da gerekli.
app.UseStaticFiles();

// Önce route bulunur, sonra kim olduğu (Authentication), sonra yetkisi (Authorization).
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// /mcp ucu sadece geçerli API anahtarıyla açılır; anahtarsız istek 401 alır.
app.MapMcp("/mcp")
    .RequireAuthorization(new AuthorizeAttribute { AuthenticationSchemes = ApiAnahtari.Sema });

// {id:int?} sayesinde /Hizmet/Detay/abc eşleşmez, temiz bir 404 döner.
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id:int?}")
    .WithStaticAssets();

app.Run();

// /api ile başlayan isteklere HTTP kodu, diğerlerine sayfa yönlendirmesi.
static Task SayfayaYaDaKoda(RedirectContext<CookieAuthenticationOptions> c, int kod)
{
    if (c.Request.Path.StartsWithSegments("/api"))
        c.Response.StatusCode = kod;
    else
        c.Response.Redirect(c.RedirectUri);
    return Task.CompletedTask;
}
