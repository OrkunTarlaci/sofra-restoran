using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RestoranSistemi.Migrations
{
    /// <inheritdoc />
    public partial class GunSonuZRaporu : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "GunSonlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Baslangic = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Bitis = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Personel = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    HesapSayisi = table.Column<int>(type: "INTEGER", nullable: false),
                    OdemeSayisi = table.Column<int>(type: "INTEGER", nullable: false),
                    NakitToplam = table.Column<decimal>(type: "TEXT", nullable: false),
                    KartToplam = table.Column<decimal>(type: "TEXT", nullable: false),
                    IndirimToplam = table.Column<decimal>(type: "TEXT", nullable: false),
                    IptalSayisi = table.Column<int>(type: "INTEGER", nullable: false),
                    IptalTutari = table.Column<decimal>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GunSonlari", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GunSonlari");
        }
    }
}
