using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Dumen.Infrastructure.Veri.Migrations
{
    /// <inheritdoc />
    public partial class OturumAnahtarlari : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OturumAnahtarlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    KullaniciId = table.Column<int>(type: "integer", nullable: false),
                    Ozet = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    BitisTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OturumAnahtarlari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OturumAnahtarlari_Kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OturumAnahtarlari_KullaniciId",
                table: "OturumAnahtarlari",
                column: "KullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_OturumAnahtarlari_Ozet",
                table: "OturumAnahtarlari",
                column: "Ozet",
                unique: true);

            // Supabase'in dışarıya açık veri API'si bu tabloya erişemesin; tablonun sahibi olan sunucu etkilenmez
            migrationBuilder.Sql("ALTER TABLE \"OturumAnahtarlari\" ENABLE ROW LEVEL SECURITY;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OturumAnahtarlari");
        }
    }
}
