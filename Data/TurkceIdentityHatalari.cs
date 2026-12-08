using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Data;

// Identity'nin İngilizce hata mesajlarını Türkçe yapar.
public class TurkceIdentityHatalari : IdentityErrorDescriber
{
    // Kullanıcı adı = e-posta olduğu için iki hata da aynı anlama gelir.
    public override IdentityError DuplicateUserName(string userName) =>
        Hata(nameof(DuplicateUserName), "Bu e-posta ile kayıtlı bir hesap zaten var.");

    public override IdentityError DuplicateEmail(string email) =>
        Hata(nameof(DuplicateEmail), "Bu e-posta ile kayıtlı bir hesap zaten var.");

    public override IdentityError InvalidUserName(string? userName) =>
        Hata(nameof(InvalidUserName), "E-postada sadece İngilizce harf, rakam ve - . _ @ + kullanılabilir.");

    public override IdentityError InvalidEmail(string? email) =>
        Hata(nameof(InvalidEmail), "Geçerli bir e-posta adresi girin.");

    public override IdentityError PasswordTooShort(int length) =>
        Hata(nameof(PasswordTooShort), $"Şifre en az {length} karakter olmalı.");

    public override IdentityError DefaultError() =>
        Hata(nameof(DefaultError), "Beklenmeyen bir hata oluştu.");

    private static IdentityError Hata(string kod, string aciklama) =>
        new() { Code = kod, Description = aciklama };
}
