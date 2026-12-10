using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VetKlinik.Migrations
{
    /// <inheritdoc />
    public partial class HizmetDogrulama : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Boş: SQLite'ta TEXT'in uzunluk sınırı yok, tablo değişmez.
            // Sadece model özeti (snapshot) güncellenir; yoksa MigrateAsync hata verir.
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
