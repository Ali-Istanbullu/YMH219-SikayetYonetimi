using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace SikayetYonetimi.Infrastructure.Veritabani.Migrations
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
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "departmanlar",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Ad = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Aktif = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_departmanlar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    RoleId = table.Column<Guid>(type: "uuid", nullable: false),
                    ClaimType = table.Column<string>(type: "text", nullable: true),
                    ClaimValue = table.Column<string>(type: "text", nullable: true)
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
                name: "AspNetUsers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AdSoyad = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    DepartmanId = table.Column<Guid>(type: "uuid", nullable: true),
                    Aktif = table.Column<bool>(type: "boolean", nullable: false),
                    KayitZamani = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UserName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                    PasswordHash = table.Column<string>(type: "text", nullable: true),
                    SecurityStamp = table.Column<string>(type: "text", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "text", nullable: true),
                    PhoneNumber = table.Column<string>(type: "text", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUsers_departmanlar_DepartmanId",
                        column: x => x.DepartmanId,
                        principalTable: "departmanlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ClaimType = table.Column<string>(type: "text", nullable: true),
                    ClaimValue = table.Column<string>(type: "text", nullable: true)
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
                    LoginProvider = table.Column<string>(type: "text", nullable: false),
                    ProviderKey = table.Column<string>(type: "text", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "text", nullable: true),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false)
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
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RoleId = table.Column<Guid>(type: "uuid", nullable: false)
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
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    LoginProvider = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Value = table.Column<string>(type: "text", nullable: true)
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
                name: "sikayetler",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    VatandasId = table.Column<Guid>(type: "uuid", nullable: false),
                    Baslik = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    OrijinalMetin = table.Column<string>(type: "character varying(5000)", maxLength: 5000, nullable: false),
                    Metin = table.Column<string>(type: "character varying(5000)", maxLength: 5000, nullable: false),
                    Oncelik = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Duygu = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    DepartmanId = table.Column<Guid>(type: "uuid", nullable: true),
                    Durum = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    OtoCozumMetni = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    YapayZekaKullanildi = table.Column<bool>(type: "boolean", nullable: false),
                    OlusturmaZamani = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CozumZamani = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CozumSekli = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sikayetler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sikayetler_AspNetUsers_VatandasId",
                        column: x => x.VatandasId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sikayetler_departmanlar_DepartmanId",
                        column: x => x.DepartmanId,
                        principalTable: "departmanlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "yapay_zeka_kullanimlari",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    KullaniciId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrijinalMetin = table.Column<string>(type: "character varying(5000)", maxLength: 5000, nullable: false),
                    DuzeltilmisMetin = table.Column<string>(type: "character varying(5000)", maxLength: 5000, nullable: false),
                    Duygu = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    OnerilenDepartmanId = table.Column<Guid>(type: "uuid", nullable: true),
                    OtoCozum = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    Zaman = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    SikayetId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_yapay_zeka_kullanimlari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_yapay_zeka_kullanimlari_AspNetUsers_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "yenileme_anahtarlari",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    KullaniciId = table.Column<Guid>(type: "uuid", nullable: false),
                    Ozet = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    OlusturmaZamani = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    SonKullanma = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    IptalZamani = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    YerineGecenId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_yenileme_anahtarlari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_yenileme_anahtarlari_AspNetUsers_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ekler",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SikayetId = table.Column<Guid>(type: "uuid", nullable: false),
                    DosyaAdi = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    IcerikTuru = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Boyut = table.Column<long>(type: "bigint", nullable: false),
                    DepoAnahtari = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ekler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ekler_sikayetler_SikayetId",
                        column: x => x.SikayetId,
                        principalTable: "sikayetler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "mesajlar",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SikayetId = table.Column<Guid>(type: "uuid", nullable: false),
                    GonderenId = table.Column<Guid>(type: "uuid", nullable: false),
                    VatandastanMi = table.Column<bool>(type: "boolean", nullable: false),
                    Metin = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    NihaiCozumMu = table.Column<bool>(type: "boolean", nullable: false),
                    Zaman = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_mesajlar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_mesajlar_sikayetler_SikayetId",
                        column: x => x.SikayetId,
                        principalTable: "sikayetler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "sikayet_hareketleri",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SikayetId = table.Column<Guid>(type: "uuid", nullable: false),
                    Tur = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    KullaniciId = table.Column<Guid>(type: "uuid", nullable: true),
                    EskiDepartmanId = table.Column<Guid>(type: "uuid", nullable: true),
                    YeniDepartmanId = table.Column<Guid>(type: "uuid", nullable: true),
                    Aciklama = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Zaman = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sikayet_hareketleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sikayet_hareketleri_sikayetler_SikayetId",
                        column: x => x.SikayetId,
                        principalTable: "sikayetler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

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
                name: "IX_AspNetUsers_DepartmanId",
                table: "AspNetUsers",
                column: "DepartmanId");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_departmanlar_Ad",
                table: "departmanlar",
                column: "Ad",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ekler_SikayetId",
                table: "ekler",
                column: "SikayetId");

            migrationBuilder.CreateIndex(
                name: "IX_mesajlar_SikayetId_Zaman",
                table: "mesajlar",
                columns: new[] { "SikayetId", "Zaman" });

            migrationBuilder.CreateIndex(
                name: "IX_sikayet_hareketleri_SikayetId_Zaman",
                table: "sikayet_hareketleri",
                columns: new[] { "SikayetId", "Zaman" });

            migrationBuilder.CreateIndex(
                name: "IX_sikayetler_DepartmanId_Durum_OlusturmaZamani",
                table: "sikayetler",
                columns: new[] { "DepartmanId", "Durum", "OlusturmaZamani" });

            migrationBuilder.CreateIndex(
                name: "IX_sikayetler_Durum_CozumZamani",
                table: "sikayetler",
                columns: new[] { "Durum", "CozumZamani" });

            migrationBuilder.CreateIndex(
                name: "IX_sikayetler_Durum_OlusturmaZamani",
                table: "sikayetler",
                columns: new[] { "Durum", "OlusturmaZamani" });

            migrationBuilder.CreateIndex(
                name: "IX_sikayetler_VatandasId_OlusturmaZamani",
                table: "sikayetler",
                columns: new[] { "VatandasId", "OlusturmaZamani" });

            migrationBuilder.CreateIndex(
                name: "IX_yapay_zeka_kullanimlari_KullaniciId_Zaman",
                table: "yapay_zeka_kullanimlari",
                columns: new[] { "KullaniciId", "Zaman" });

            migrationBuilder.CreateIndex(
                name: "IX_yapay_zeka_kullanimlari_Zaman",
                table: "yapay_zeka_kullanimlari",
                column: "Zaman");

            migrationBuilder.CreateIndex(
                name: "IX_yenileme_anahtarlari_KullaniciId",
                table: "yenileme_anahtarlari",
                column: "KullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_yenileme_anahtarlari_Ozet",
                table: "yenileme_anahtarlari",
                column: "Ozet",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_yenileme_anahtarlari_SonKullanma",
                table: "yenileme_anahtarlari",
                column: "SonKullanma");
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
                name: "ekler");

            migrationBuilder.DropTable(
                name: "mesajlar");

            migrationBuilder.DropTable(
                name: "sikayet_hareketleri");

            migrationBuilder.DropTable(
                name: "yapay_zeka_kullanimlari");

            migrationBuilder.DropTable(
                name: "yenileme_anahtarlari");

            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "sikayetler");

            migrationBuilder.DropTable(
                name: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "departmanlar");
        }
    }
}
