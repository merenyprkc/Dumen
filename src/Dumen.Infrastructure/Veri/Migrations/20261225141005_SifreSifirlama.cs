using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Dumen.Infrastructure.Veri.Migrations
{
    /// <inheritdoc />
    public partial class SifreSifirlama : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SifreSifirlamaKodlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    KullaniciId = table.Column<int>(type: "integer", nullable: false),
                    Ozet = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    DenemeSayisi = table.Column<int>(type: "integer", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    BitisTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SifreSifirlamaKodlari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SifreSifirlamaKodlari_Kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SifreSifirlamaKodlari_KullaniciId",
                table: "SifreSifirlamaKodlari",
                column: "KullaniciId");

            // Supabase'in dışarıya açık veri API'si bu tabloya erişemesin; tablonun sahibi olan sunucu etkilenmez
            migrationBuilder.Sql("ALTER TABLE \"SifreSifirlamaKodlari\" ENABLE ROW LEVEL SECURITY;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SifreSifirlamaKodlari");
        }
    }
}
