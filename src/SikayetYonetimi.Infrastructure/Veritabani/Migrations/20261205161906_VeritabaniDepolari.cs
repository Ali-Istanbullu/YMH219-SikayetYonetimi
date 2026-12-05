using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace SikayetYonetimi.Infrastructure.Veritabani.Migrations
{
    /// <inheritdoc />
    public partial class VeritabaniDepolari : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ek_dosyalari",
                columns: table => new
                {
                    Anahtar = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Icerik = table.Column<byte[]>(type: "bytea", nullable: false),
                    OlusturmaZamani = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ek_dosyalari", x => x.Anahtar);
                });

            migrationBuilder.CreateTable(
                name: "veri_koruma_anahtarlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Ad = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Xml = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_veri_koruma_anahtarlari", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ek_dosyalari");

            migrationBuilder.DropTable(
                name: "veri_koruma_anahtarlari");
        }
    }
}
