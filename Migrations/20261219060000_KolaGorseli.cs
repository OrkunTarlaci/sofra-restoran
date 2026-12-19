using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using RestoranSistemi.Data;

#nullable disable

namespace RestoranSistemi.Migrations
{
    /// <summary>Kolaya markasız bir fotoğraf eklendi; açıklama fotoğrafa uyduruldu.</summary>
    [DbContext(typeof(UygulamaDbContext))]
    [Migration("20261219060000_KolaGorseli")]
    public partial class KolaGorseli : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE Urunler SET Aciklama = '33 cl, buzlu ve limonlu', GorselYolu = '/img/menu/urun-21.jpg' WHERE Id = 21;");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE Urunler SET Aciklama = '33 cl kutu', GorselYolu = NULL WHERE Id = 21;");
        }
    }
}
