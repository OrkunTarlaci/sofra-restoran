using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace RestoranSistemi.Migrations
{
    /// <inheritdoc />
    public partial class KampanyaSecenekHesapBolme : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "KampanyaAdi",
                table: "SiparisKalemleri",
                type: "TEXT",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ListeFiyati",
                table: "SiparisKalemleri",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Not",
                table: "SiparisKalemleri",
                type: "TEXT",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "OdenenAdet",
                table: "SiparisKalemleri",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Secenekler",
                table: "SiparisKalemleri",
                type: "TEXT",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "EsitBolumKisi",
                table: "Adisyonlar",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "EsitBolumOdenen",
                table: "Adisyonlar",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "Kampanyalar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Ad = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false),
                    Aciklama = table.Column<string>(type: "TEXT", maxLength: 160, nullable: true),
                    Tur = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    IndirimYuzde = table.Column<int>(type: "INTEGER", nullable: true),
                    PaketFiyati = table.Column<decimal>(type: "TEXT", nullable: true),
                    BaslangicSaati = table.Column<TimeOnly>(type: "TEXT", nullable: true),
                    BitisSaati = table.Column<TimeOnly>(type: "TEXT", nullable: true),
                    Aktif = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Kampanyalar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Odemeler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    AdisyonId = table.Column<int>(type: "INTEGER", nullable: false),
                    Zaman = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Tutar = table.Column<decimal>(type: "TEXT", nullable: false),
                    Yontem = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    Alinan = table.Column<decimal>(type: "TEXT", nullable: true),
                    Personel = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Aciklama = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Odemeler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Odemeler_Adisyonlar_AdisyonId",
                        column: x => x.AdisyonId,
                        principalTable: "Adisyonlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UrunSecenekleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    UrunId = table.Column<int>(type: "INTEGER", nullable: false),
                    Grup = table.Column<string>(type: "TEXT", maxLength: 30, nullable: true),
                    Ad = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    EkFiyat = table.Column<decimal>(type: "TEXT", nullable: false),
                    Sira = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UrunSecenekleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UrunSecenekleri_Urunler_UrunId",
                        column: x => x.UrunId,
                        principalTable: "Urunler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "KampanyaUrunleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    KampanyaId = table.Column<int>(type: "INTEGER", nullable: false),
                    UrunId = table.Column<int>(type: "INTEGER", nullable: false),
                    Adet = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KampanyaUrunleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KampanyaUrunleri_Kampanyalar_KampanyaId",
                        column: x => x.KampanyaId,
                        principalTable: "Kampanyalar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_KampanyaUrunleri_Urunler_UrunId",
                        column: x => x.UrunId,
                        principalTable: "Urunler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OdemeKalemleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    OdemeId = table.Column<int>(type: "INTEGER", nullable: false),
                    SiparisKalemiId = table.Column<int>(type: "INTEGER", nullable: true),
                    UrunAdi = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Adet = table.Column<int>(type: "INTEGER", nullable: false),
                    Tutar = table.Column<decimal>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OdemeKalemleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OdemeKalemleri_Odemeler_OdemeId",
                        column: x => x.OdemeId,
                        principalTable: "Odemeler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_OdemeKalemleri_SiparisKalemleri_SiparisKalemiId",
                        column: x => x.SiparisKalemiId,
                        principalTable: "SiparisKalemleri",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.InsertData(
                table: "Kampanyalar",
                columns: new[] { "Id", "Aciklama", "Ad", "Aktif", "BaslangicSaati", "BitisSaati", "IndirimYuzde", "PaketFiyati", "Tur" },
                values: new object[,]
                {
                    { 1, "Adana kebap, ayran ve fırın sütlaç", "Öğle menüsü", true, new TimeOnly(11, 30, 0), new TimeOnly(15, 0, 0), null, 520m, "MenuPaketi" },
                    { 2, "Çay, kahve ve tatlılarda %25 indirim", "İkindi çayı", true, new TimeOnly(15, 0, 0), new TimeOnly(18, 0, 0), 25, null, "UrunIndirimi" },
                    { 3, "Bütün pidelerde %15 indirim", "Pide şenliği", true, null, null, 15, null, "UrunIndirimi" },
                    { 4, "2 kıymalı, 1 kaşarlı pide ve 4 ayran", "Aile paketi", true, null, null, null, 850m, "MenuPaketi" }
                });

            migrationBuilder.InsertData(
                table: "UrunSecenekleri",
                columns: new[] { "Id", "Ad", "EkFiyat", "Grup", "Sira", "UrunId" },
                values: new object[,]
                {
                    { 1, "Acılı", 0m, "Acı", 1, 7 },
                    { 2, "Acısız", 0m, "Acı", 2, 7 },
                    { 3, "Soğansız", 0m, null, 3, 7 },
                    { 4, "Ekstra közlenmiş biber", 25m, null, 4, 7 },
                    { 5, "Pilav", 0m, "Yanında", 5, 8 },
                    { 6, "Patates kızartması", 20m, "Yanında", 6, 8 },
                    { 7, "Acılı sos", 0m, null, 7, 8 },
                    { 8, "Yoğurtsuz", 0m, null, 8, 9 },
                    { 9, "Ekstra tereyağı", 30m, null, 9, 9 },
                    { 10, "Az pişmiş", 0m, "Pişme", 10, 10 },
                    { 11, "Orta pişmiş", 0m, "Pişme", 11, 10 },
                    { 12, "İyi pişmiş", 0m, "Pişme", 12, 10 },
                    { 13, "Soğansız", 0m, null, 13, 10 },
                    { 14, "Ekstra köfte (4 adet)", 120m, null, 14, 10 },
                    { 15, "Soğansız", 0m, null, 15, 12 },
                    { 16, "Yumurtalı", 20m, null, 16, 12 },
                    { 17, "Yumurtalı", 20m, null, 17, 13 },
                    { 18, "Ekstra kaşar", 35m, null, 18, 13 },
                    { 19, "Ekstra kaşar", 35m, null, 19, 14 },
                    { 20, "Dondurmalı", 40m, null, 20, 15 },
                    { 21, "Normal", 0m, "Demi", 21, 19 },
                    { 22, "Açık", 0m, "Demi", 22, 19 },
                    { 23, "Koyu", 0m, "Demi", 23, 19 },
                    { 24, "Sade", 0m, "Şeker", 24, 20 },
                    { 25, "Az şekerli", 0m, "Şeker", 25, 20 },
                    { 26, "Orta", 0m, "Şeker", 26, 20 },
                    { 27, "Şekerli", 0m, "Şeker", 27, 20 },
                    { 28, "Buzlu", 0m, "Buz", 28, 21 },
                    { 29, "Buzsuz", 0m, "Buz", 29, 21 }
                });

            migrationBuilder.InsertData(
                table: "KampanyaUrunleri",
                columns: new[] { "Id", "Adet", "KampanyaId", "UrunId" },
                values: new object[,]
                {
                    { 1, 1, 1, 7 },
                    { 2, 1, 1, 18 },
                    { 3, 1, 1, 16 },
                    { 4, 1, 2, 19 },
                    { 5, 1, 2, 20 },
                    { 6, 1, 2, 15 },
                    { 7, 1, 2, 17 },
                    { 8, 1, 3, 12 },
                    { 9, 1, 3, 13 },
                    { 10, 1, 3, 14 },
                    { 11, 2, 4, 12 },
                    { 12, 1, 4, 13 },
                    { 13, 4, 4, 18 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_KampanyaUrunleri_KampanyaId",
                table: "KampanyaUrunleri",
                column: "KampanyaId");

            migrationBuilder.CreateIndex(
                name: "IX_KampanyaUrunleri_UrunId",
                table: "KampanyaUrunleri",
                column: "UrunId");

            migrationBuilder.CreateIndex(
                name: "IX_OdemeKalemleri_OdemeId",
                table: "OdemeKalemleri",
                column: "OdemeId");

            migrationBuilder.CreateIndex(
                name: "IX_OdemeKalemleri_SiparisKalemiId",
                table: "OdemeKalemleri",
                column: "SiparisKalemiId");

            migrationBuilder.CreateIndex(
                name: "IX_Odemeler_AdisyonId",
                table: "Odemeler",
                column: "AdisyonId");

            migrationBuilder.CreateIndex(
                name: "IX_UrunSecenekleri_UrunId",
                table: "UrunSecenekleri",
                column: "UrunId");

            // Bu sürümden önce kapanan hesaplar tek ödemeyle kapanmıştı. Kasa raporu artık ödemeler
            // tablosundan hesaplandığı için o hesaplar da birer ödeme kaydı olarak taşınır.
            migrationBuilder.Sql(@"
                INSERT INTO Odemeler (AdisyonId, Zaman, Tutar, Yontem, Alinan, Personel, Aciklama)
                SELECT Id, COALESCE(KapanisZamani, AcilisZamani), COALESCE(OdenenToplam, 0), COALESCE(OdemeYontemi, 'Nakit'),
                       CASE WHEN OdemeYontemi = 'Nakit' THEN AlinanTutar END, KapatanPersonel, 'Hesabın tamamı'
                FROM Adisyonlar WHERE Durum = 'Kapandi';");
            migrationBuilder.Sql(@"
                UPDATE SiparisKalemleri SET OdenenAdet = Adet
                WHERE SiparisId IN (SELECT s.Id FROM Siparisler s JOIN Adisyonlar a ON a.Id = s.AdisyonId WHERE a.Durum = 'Kapandi');");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "KampanyaUrunleri");

            migrationBuilder.DropTable(
                name: "OdemeKalemleri");

            migrationBuilder.DropTable(
                name: "UrunSecenekleri");

            migrationBuilder.DropTable(
                name: "Kampanyalar");

            migrationBuilder.DropTable(
                name: "Odemeler");

            migrationBuilder.DropColumn(
                name: "KampanyaAdi",
                table: "SiparisKalemleri");

            migrationBuilder.DropColumn(
                name: "ListeFiyati",
                table: "SiparisKalemleri");

            migrationBuilder.DropColumn(
                name: "Not",
                table: "SiparisKalemleri");

            migrationBuilder.DropColumn(
                name: "OdenenAdet",
                table: "SiparisKalemleri");

            migrationBuilder.DropColumn(
                name: "Secenekler",
                table: "SiparisKalemleri");

            migrationBuilder.DropColumn(
                name: "EsitBolumKisi",
                table: "Adisyonlar");

            migrationBuilder.DropColumn(
                name: "EsitBolumOdenen",
                table: "Adisyonlar");
        }
    }
}
