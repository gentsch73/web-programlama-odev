using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Servisler;

// Tarayıcı çerezle girer; REST istemcisi ve MCP istemcisi (Claude Code, Inspector...) çerez taşıyamaz.
// Onlar için kullanıcı hesabından bir API anahtarı üretir, isteğe "Authorization: Bearer vk_..." ekler.
public static class ApiAnahtari
{
    public const string Sema = "Anahtar";             // sadece anahtar (MCP ucu)
    public const string CerezYaDaAnahtar = "Api";    // REST API: tarayıcı çerezi ya da anahtar
    public const string Onek = "vk_";

    // 32 rastgele bayt → tahmin edilemez anahtar.
    public static string Uret() =>
        Onek + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));

    // Veritabanında anahtarın kendisi değil SHA-256 özeti tutulur (parola gibi).
    // Veritabanı sızsa bile anahtar elde edilemez.
    public static string Ozet(string anahtar) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(anahtar)));
}

// "Bearer vk_..." başlığını okuyup kullanıcıyı bulan kimlik doğrulayıcı.
public class AnahtarDogrulayici : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private readonly VetKlinikContext _db;
    private readonly IUserClaimsPrincipalFactory<Kullanici> _kimlikFabrikasi;

    public AnahtarDogrulayici(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger,
        UrlEncoder encoder, VetKlinikContext db, IUserClaimsPrincipalFactory<Kullanici> kimlikFabrikasi)
        : base(options, logger, encoder)
    {
        _db = db;
        _kimlikFabrikasi = kimlikFabrikasi;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var baslik = Request.Headers.Authorization.ToString();
        if (!baslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult();   // başlık yok: bu şema ilgilenmez

        var anahtar = baslik["Bearer ".Length..].Trim();
        if (!anahtar.StartsWith(ApiAnahtari.Onek))
            return AuthenticateResult.Fail("Geçersiz API anahtarı.");

        var ozet = ApiAnahtari.Ozet(anahtar);
        var kullanici = await _db.Users.FirstOrDefaultAsync(k => k.ApiAnahtariOzeti == ozet);
        if (kullanici is null)
            return AuthenticateResult.Fail("Geçersiz API anahtarı.");

        // Çerezle girişteki kimliğin aynısı (id, e-posta, roller) oluşturulur.
        // Böylece IsInRole ve Erisim.cs filtreleri API'de de aynı çalışır.
        var kimlik = await _kimlikFabrikasi.CreateAsync(kullanici);
        return AuthenticateResult.Success(new AuthenticationTicket(kimlik, Scheme.Name));
    }

    // Anahtarsız istek: 401 ve hangi yöntemin beklendiği.
    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = "Bearer";
        return Task.CompletedTask;
    }
}
