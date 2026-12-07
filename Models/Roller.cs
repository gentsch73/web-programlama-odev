namespace VetKlinik.Models;

// Rol adları tek yerde; [Authorize(Roles = Roller.Admin)] gibi kullanılır.
// Elle "Admin" yazmak yerine bunu kullanırsak yazım hatasını derleyici yakalar.
public static class Roller
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Uye = "Uye";
}
