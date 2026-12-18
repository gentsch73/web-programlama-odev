using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Models;

// Sisteme giriş yapan herkes (admin, veteriner, hayvan sahibi).
// IdentityUser e-posta, parola özeti, telefon gibi alanları zaten getirir.
public class Kullanici : IdentityUser
{
    public string AdSoyad { get; set; } = "";

    // REST API / MCP anahtarının SHA-256 özeti. Anahtarın kendisi saklanmaz.
    public string? ApiAnahtariOzeti { get; set; }

    // Bire-çok: bir sahibin birden çok evcil hayvanı olur.
    public List<EvcilHayvan> EvcilHayvanlar { get; set; } = [];
}
