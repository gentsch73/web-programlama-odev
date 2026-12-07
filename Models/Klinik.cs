namespace VetKlinik.Models;

// Tek klinikli uygulama: tabloda bir satır olur, admin düzenler.
public class Klinik
{
    public int Id { get; set; }
    public string Ad { get; set; } = "";
    public string Adres { get; set; } = "";
    public string Telefon { get; set; } = "";

    // Çalışma saatleri. Hekim müsaitlikleri bu aralığın içinde olmalı.
    public TimeOnly AcilisSaati { get; set; }
    public TimeOnly KapanisSaati { get; set; }
}
