using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Dumen.Infrastructure.Veri.Migrations
{
    /// <inheritdoc />
    public partial class KullanilmayanTablolar : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Özel alan değerleri özel alanlara bağlı olduğu için önce silinir
            foreach (var tablo in new[]
                     {
                         "AiIstekKayitlari", "AiKotalari", "AiOnerileri", "Bildirimler",
                         "GorevBagimliliklari", "OzelAlanDegerleri", "ZamanKayitlari", "OzelAlanlar",
                     })
                migrationBuilder.Sql(BossaSil(tablo));
        }

        /// <summary>Veritabanı canlı olduğu için tablo yalnızca boşsa silinir; içinde kayıt varsa olduğu gibi kalır.</summary>
        private static string BossaSil(string tablo) => $"""
            DO $$
            BEGIN
                LOCK TABLE "{tablo}" IN ACCESS EXCLUSIVE MODE;
                IF EXISTS (SELECT 1 FROM "{tablo}") THEN
                    RAISE WARNING '{tablo} bos degil, silinmedi';
                ELSE
                    DROP TABLE "{tablo}";
                END IF;
            END $$;
            """;

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AiIstekKayitlari",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Basarili = table.Column<bool>(type: "boolean", nullable: false),
                    CiktiToken = table.Column<int>(type: "integer", nullable: true),
                    GirdiToken = table.Column<int>(type: "integer", nullable: true),
                    Hata = table.Column<string>(type: "text", nullable: true),
                    KullaniciId = table.Column<int>(type: "integer", nullable: true),
                    Model = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Ozellik = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SureMs = table.Column<int>(type: "integer", nullable: false),
                    Tarih = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiIstekKayitlari", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AiKotalari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    EkipId = table.Column<int>(type: "integer", nullable: true),
                    GuncellemeTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    GuncelleyenId = table.Column<int>(type: "integer", nullable: true),
                    GunlukIstekLimiti = table.Column<int>(type: "integer", nullable: false),
                    GunlukTokenLimiti = table.Column<int>(type: "integer", nullable: true),
                    KullaniciId = table.Column<int>(type: "integer", nullable: true),
                    OlusturanId = table.Column<int>(type: "integer", nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    SilindiMi = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiKotalari", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AiOnerileri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Durum = table.Column<int>(type: "integer", nullable: false),
                    GuncellemeTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    GuncelleyenId = table.Column<int>(type: "integer", nullable: true),
                    IliskiliId = table.Column<int>(type: "integer", nullable: false),
                    IliskiliTur = table.Column<int>(type: "integer", nullable: false),
                    OlusturanId = table.Column<int>(type: "integer", nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    OnerilenIcerikJson = table.Column<string>(type: "text", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    SilindiMi = table.Column<bool>(type: "boolean", nullable: false),
                    Tur = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiOnerileri", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Bildirimler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    KullaniciId = table.Column<int>(type: "integer", nullable: false),
                    Baslik = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    GuncellemeTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    GuncelleyenId = table.Column<int>(type: "integer", nullable: true),
                    IliskiliId = table.Column<int>(type: "integer", nullable: true),
                    IliskiliTur = table.Column<int>(type: "integer", nullable: true),
                    Mesaj = table.Column<string>(type: "text", nullable: true),
                    OkunduMu = table.Column<bool>(type: "boolean", nullable: false),
                    OlusturanId = table.Column<int>(type: "integer", nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    SilindiMi = table.Column<bool>(type: "boolean", nullable: false),
                    Tur = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Bildirimler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Bildirimler_Kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GorevBagimliliklari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    OncekiGorevId = table.Column<int>(type: "integer", nullable: false),
                    SonrakiGorevId = table.Column<int>(type: "integer", nullable: false),
                    GecikmeGun = table.Column<int>(type: "integer", nullable: false),
                    GuncellemeTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    GuncelleyenId = table.Column<int>(type: "integer", nullable: true),
                    OlusturanId = table.Column<int>(type: "integer", nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    SilindiMi = table.Column<bool>(type: "boolean", nullable: false),
                    Tur = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GorevBagimliliklari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GorevBagimliliklari_Gorevler_OncekiGorevId",
                        column: x => x.OncekiGorevId,
                        principalTable: "Gorevler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GorevBagimliliklari_Gorevler_SonrakiGorevId",
                        column: x => x.SonrakiGorevId,
                        principalTable: "Gorevler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OzelAlanlar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ProjeId = table.Column<int>(type: "integer", nullable: false),
                    Ad = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    GuncellemeTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    GuncelleyenId = table.Column<int>(type: "integer", nullable: true),
                    OlusturanId = table.Column<int>(type: "integer", nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    Secenekler = table.Column<string>(type: "text", nullable: true),
                    SilindiMi = table.Column<bool>(type: "boolean", nullable: false),
                    Tur = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OzelAlanlar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OzelAlanlar_Projeler_ProjeId",
                        column: x => x.ProjeId,
                        principalTable: "Projeler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ZamanKayitlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    GorevId = table.Column<int>(type: "integer", nullable: false),
                    KullaniciId = table.Column<int>(type: "integer", nullable: false),
                    Aciklama = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Baslangic = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    Bitis = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    FaturalandirilabilirMi = table.Column<bool>(type: "boolean", nullable: false),
                    GuncellemeTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    GuncelleyenId = table.Column<int>(type: "integer", nullable: true),
                    OlusturanId = table.Column<int>(type: "integer", nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    SilindiMi = table.Column<bool>(type: "boolean", nullable: false),
                    SureDakika = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ZamanKayitlari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ZamanKayitlari_Gorevler_GorevId",
                        column: x => x.GorevId,
                        principalTable: "Gorevler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ZamanKayitlari_Kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OzelAlanDegerleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    GorevId = table.Column<int>(type: "integer", nullable: false),
                    OzelAlanId = table.Column<int>(type: "integer", nullable: false),
                    Deger = table.Column<string>(type: "text", nullable: true),
                    GuncellemeTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    GuncelleyenId = table.Column<int>(type: "integer", nullable: true),
                    OlusturanId = table.Column<int>(type: "integer", nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    SilindiMi = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OzelAlanDegerleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OzelAlanDegerleri_Gorevler_GorevId",
                        column: x => x.GorevId,
                        principalTable: "Gorevler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OzelAlanDegerleri_OzelAlanlar_OzelAlanId",
                        column: x => x.OzelAlanId,
                        principalTable: "OzelAlanlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AiIstekKayitlari_KullaniciId_Tarih",
                table: "AiIstekKayitlari",
                columns: new[] { "KullaniciId", "Tarih" });

            migrationBuilder.CreateIndex(
                name: "IX_Bildirimler_KullaniciId_OkunduMu",
                table: "Bildirimler",
                columns: new[] { "KullaniciId", "OkunduMu" });

            migrationBuilder.CreateIndex(
                name: "IX_GorevBagimliliklari_OncekiGorevId",
                table: "GorevBagimliliklari",
                column: "OncekiGorevId");

            migrationBuilder.CreateIndex(
                name: "IX_GorevBagimliliklari_SonrakiGorevId",
                table: "GorevBagimliliklari",
                column: "SonrakiGorevId");

            migrationBuilder.CreateIndex(
                name: "IX_OzelAlanDegerleri_GorevId",
                table: "OzelAlanDegerleri",
                column: "GorevId");

            migrationBuilder.CreateIndex(
                name: "IX_OzelAlanDegerleri_OzelAlanId",
                table: "OzelAlanDegerleri",
                column: "OzelAlanId");

            migrationBuilder.CreateIndex(
                name: "IX_OzelAlanlar_ProjeId",
                table: "OzelAlanlar",
                column: "ProjeId");

            migrationBuilder.CreateIndex(
                name: "IX_ZamanKayitlari_GorevId",
                table: "ZamanKayitlari",
                column: "GorevId");

            migrationBuilder.CreateIndex(
                name: "IX_ZamanKayitlari_KullaniciId",
                table: "ZamanKayitlari",
                column: "KullaniciId");
        }
    }
}
