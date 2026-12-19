using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace RestoranSistemi.Migrations
{
    /// <inheritdoc />
    public partial class IlkKurulum : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AspNetRoles",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUsers",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    AdSoyad = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    UserName = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "INTEGER", nullable: false),
                    PasswordHash = table.Column<string>(type: "TEXT", nullable: true),
                    SecurityStamp = table.Column<string>(type: "TEXT", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "TEXT", nullable: true),
                    PhoneNumber = table.Column<string>(type: "TEXT", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "INTEGER", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Kategoriler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Ad = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Sira = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Kategoriler", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Masalar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    No = table.Column<int>(type: "INTEGER", nullable: false),
                    Bolge = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    Kapasite = table.Column<int>(type: "INTEGER", nullable: false),
                    Kod = table.Column<string>(type: "TEXT", maxLength: 12, nullable: false),
                    OturmaZamani = table.Column<DateTime>(type: "TEXT", nullable: true),
                    KisiSayisi = table.Column<int>(type: "INTEGER", nullable: true),
                    CagriTuru = table.Column<string>(type: "TEXT", nullable: true),
                    CagriZamani = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Masalar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    RoleId = table.Column<string>(type: "TEXT", nullable: false),
                    ClaimType = table.Column<string>(type: "TEXT", nullable: true),
                    ClaimValue = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    UserId = table.Column<string>(type: "TEXT", nullable: false),
                    ClaimType = table.Column<string>(type: "TEXT", nullable: true),
                    ClaimValue = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "TEXT", nullable: false),
                    ProviderKey = table.Column<string>(type: "TEXT", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "TEXT", nullable: true),
                    UserId = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "TEXT", nullable: false),
                    RoleId = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "TEXT", nullable: false),
                    LoginProvider = table.Column<string>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Value = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Urunler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Ad = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                    Aciklama = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    Fiyat = table.Column<decimal>(type: "TEXT", nullable: false),
                    HazirlamaSuresiDk = table.Column<int>(type: "INTEGER", nullable: false),
                    Aktif = table.Column<bool>(type: "INTEGER", nullable: false),
                    GorselYolu = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    KategoriId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Urunler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Urunler_Kategoriler_KategoriId",
                        column: x => x.KategoriId,
                        principalTable: "Kategoriler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Adisyonlar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    MasaId = table.Column<int>(type: "INTEGER", nullable: false),
                    AcilisZamani = table.Column<DateTime>(type: "TEXT", nullable: false),
                    KapanisZamani = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Durum = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    OdemeYontemi = table.Column<string>(type: "TEXT", maxLength: 10, nullable: true),
                    AlinanTutar = table.Column<decimal>(type: "TEXT", nullable: true),
                    OdenenToplam = table.Column<decimal>(type: "TEXT", nullable: true),
                    KapatanPersonel = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Adisyonlar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Adisyonlar_Masalar_MasaId",
                        column: x => x.MasaId,
                        principalTable: "Masalar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Siparisler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    AdisyonId = table.Column<int>(type: "INTEGER", nullable: false),
                    Zaman = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Durum = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Kaynak = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    Not = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    MusteriId = table.Column<string>(type: "TEXT", nullable: true),
                    HazirlayanSef = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    BaslamaZamani = table.Column<DateTime>(type: "TEXT", nullable: true),
                    HazirZamani = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Siparisler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Siparisler_Adisyonlar_AdisyonId",
                        column: x => x.AdisyonId,
                        principalTable: "Adisyonlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Siparisler_AspNetUsers_MusteriId",
                        column: x => x.MusteriId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "SiparisKalemleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SiparisId = table.Column<int>(type: "INTEGER", nullable: false),
                    UrunId = table.Column<int>(type: "INTEGER", nullable: true),
                    UrunAdi = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                    BirimFiyat = table.Column<decimal>(type: "TEXT", nullable: false),
                    Adet = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SiparisKalemleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SiparisKalemleri_Siparisler_SiparisId",
                        column: x => x.SiparisId,
                        principalTable: "Siparisler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SiparisKalemleri_Urunler_UrunId",
                        column: x => x.UrunId,
                        principalTable: "Urunler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.InsertData(
                table: "Kategoriler",
                columns: new[] { "Id", "Ad", "Sira" },
                values: new object[,]
                {
                    { 1, "Çorbalar", 1 },
                    { 2, "Başlangıçlar", 2 },
                    { 3, "Ana yemekler", 3 },
                    { 4, "Pideler", 4 },
                    { 5, "Tatlılar", 5 },
                    { 6, "İçecekler", 6 }
                });

            migrationBuilder.InsertData(
                table: "Masalar",
                columns: new[] { "Id", "Bolge", "CagriTuru", "CagriZamani", "Kapasite", "KisiSayisi", "Kod", "No", "OturmaZamani" },
                values: new object[,]
                {
                    { 1, "Salon", null, null, 4, null, "k7q2m9xa", 1, null },
                    { 2, "Salon", null, null, 4, null, "p3w8n1zt", 2, null },
                    { 3, "Salon", null, null, 6, null, "h6d4r2vb", 3, null },
                    { 4, "Salon", null, null, 2, null, "m9c5t7ke", 4, null },
                    { 5, "Salon", null, null, 4, null, "x2f8j4ls", 5, null },
                    { 6, "Salon", null, null, 8, null, "b5n1q6wp", 6, null },
                    { 7, "Bahçe", null, null, 4, null, "t8g3y9dm", 7, null },
                    { 8, "Bahçe", null, null, 6, null, "r4k7v2hc", 8, null }
                });

            migrationBuilder.InsertData(
                table: "Urunler",
                columns: new[] { "Id", "Aciklama", "Ad", "Aktif", "Fiyat", "GorselYolu", "HazirlamaSuresiDk", "KategoriId" },
                values: new object[,]
                {
                    { 1, "Limon ve kıtır ekmekle", "Mercimek çorbası", true, 120m, "/img/menu/urun-1.jpg", 5, 1 },
                    { 2, "Bulgur, kırmızı mercimek, nane", "Ezogelin çorbası", true, 120m, "/img/menu/urun-2.jpg", 5, 1 },
                    { 3, "Yoğurtlu, pirinçli", "Yayla çorbası", true, 130m, "/img/menu/urun-3.jpg", 5, 1 },
                    { 4, "Tahin, zeytinyağı, pul biber", "Humus", true, 140m, "/img/menu/urun-4.jpg", 5, 2 },
                    { 5, "Süzme yoğurt, dereotu, sarımsak", "Haydari", true, 120m, "/img/menu/urun-5.jpg", 5, 2 },
                    { 6, "4 adet, beyaz peynirli", "Sigara böreği", true, 150m, "/img/menu/urun-6.jpg", 10, 2 },
                    { 7, "Közlenmiş biber ve domatesle", "Adana kebap", true, 420m, "/img/menu/urun-7.jpg", 20, 3 },
                    { 8, "Pilav ve salata ile", "Tavuk şiş", true, 340m, "/img/menu/urun-8.jpg", 18, 3 },
                    { 9, "Tereyağı, domates sos, yoğurt", "İskender", true, 460m, "/img/menu/urun-9.jpg", 15, 3 },
                    { 10, "Piyaz eşliğinde", "Izgara köfte", true, 360m, "/img/menu/urun-10.jpg", 15, 3 },
                    { 11, "Pilav ile", "Karnıyarık", true, 300m, "/img/menu/urun-11.jpg", 10, 3 },
                    { 12, null, "Kıymalı pide", true, 280m, "/img/menu/urun-12.jpg", 15, 4 },
                    { 13, null, "Kaşarlı pide", true, 250m, "/img/menu/urun-13.jpg", 15, 4 },
                    { 14, null, "Kuşbaşılı pide", true, 320m, "/img/menu/urun-14.jpg", 18, 4 },
                    { 15, "Antep fıstıklı, sıcak servis", "Künefe", true, 220m, "/img/menu/urun-15.jpg", 12, 5 },
                    { 16, null, "Fırın sütlaç", true, 140m, "/img/menu/urun-16.jpg", 2, 5 },
                    { 17, "4 dilim", "Fıstıklı baklava", true, 260m, "/img/menu/urun-17.jpg", 2, 5 },
                    { 18, null, "Ayran", true, 50m, "/img/menu/urun-18.jpg", 1, 6 },
                    { 19, null, "Çay", true, 30m, "/img/menu/urun-19.jpg", 2, 6 },
                    { 20, null, "Türk kahvesi", true, 80m, "/img/menu/urun-20.jpg", 5, 6 },
                    { 21, "33 cl kutu", "Kola", true, 70m, null, 1, 6 },
                    { 22, "50 cl", "Su", true, 25m, "/img/menu/urun-22.jpg", 1, 6 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Adisyonlar_MasaId",
                table: "Adisyonlar",
                column: "MasaId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Masalar_Kod",
                table: "Masalar",
                column: "Kod",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Masalar_No",
                table: "Masalar",
                column: "No",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SiparisKalemleri_SiparisId",
                table: "SiparisKalemleri",
                column: "SiparisId");

            migrationBuilder.CreateIndex(
                name: "IX_SiparisKalemleri_UrunId",
                table: "SiparisKalemleri",
                column: "UrunId");

            migrationBuilder.CreateIndex(
                name: "IX_Siparisler_AdisyonId",
                table: "Siparisler",
                column: "AdisyonId");

            migrationBuilder.CreateIndex(
                name: "IX_Siparisler_MusteriId",
                table: "Siparisler",
                column: "MusteriId");

            migrationBuilder.CreateIndex(
                name: "IX_Urunler_KategoriId",
                table: "Urunler",
                column: "KategoriId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AspNetRoleClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens");

            migrationBuilder.DropTable(
                name: "SiparisKalemleri");

            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "Siparisler");

            migrationBuilder.DropTable(
                name: "Urunler");

            migrationBuilder.DropTable(
                name: "Adisyonlar");

            migrationBuilder.DropTable(
                name: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "Kategoriler");

            migrationBuilder.DropTable(
                name: "Masalar");
        }
    }
}
