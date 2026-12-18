using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Dumen.Infrastructure.Veri.Migrations
{
    /// <inheritdoc />
    public partial class Baslangic : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AiIstekKayitlari",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    KullaniciId = table.Column<int>(type: "integer", nullable: true),
                    Ozellik = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Model = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    GirdiToken = table.Column<int>(type: "integer", nullable: true),
                    CiktiToken = table.Column<int>(type: "integer", nullable: true),
                    SureMs = table.Column<int>(type: "integer", nullable: false),
                    Basarili = table.Column<bool>(type: "boolean", nullable: false),
                    Hata = table.Column<string>(type: "text", nullable: true),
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
                    KullaniciId = table.Column<int>(type: "integer", nullable: true),
                    EkipId = table.Column<int>(type: "integer", nullable: true),
                    GunlukIstekLimiti = table.Column<int>(type: "integer", nullable: false),
                    GunlukTokenLimiti = table.Column<int>(type: "integer", nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    OlusturanId = table.Column<int>(type: "integer", nullable: true),
                    GuncellemeTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    GuncelleyenId = table.Column<int>(type: "integer", nullable: true),
                    SilindiMi = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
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
                    Tur = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    IliskiliTur = table.Column<int>(type: "integer", nullable: false),
                    IliskiliId = table.Column<int>(type: "integer", nullable: false),
                    OnerilenIcerikJson = table.Column<string>(type: "text", nullable: false),
                    Durum = table.Column<int>(type: "integer", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    OlusturanId = table.Column<int>(type: "integer", nullable: true),
                    GuncellemeTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    GuncelleyenId = table.Column<int>(type: "integer", nullable: true),
                    SilindiMi = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiOnerileri", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AiPromptSablonlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Kod = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Surum = table.Column<int>(type: "integer", nullable: false),
                    SistemPromptu = table.Column<string>(type: "text", nullable: false),
                    AktifMi = table.Column<bool>(type: "boolean", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    OlusturanId = table.Column<int>(type: "integer", nullable: true),
                    GuncellemeTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    GuncelleyenId = table.Column<int>(type: "integer", nullable: true),
                    SilindiMi = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiPromptSablonlari", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AiSaglayicilar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Ad = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Tur = table.Column<int>(type: "integer", nullable: false),
                    Model = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Endpoint = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    AnahtarReferansi = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    VarsayilanMi = table.Column<bool>(type: "boolean", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    OlusturanId = table.Column<int>(type: "integer", nullable: true),
                    GuncellemeTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    GuncelleyenId = table.Column<int>(type: "integer", nullable: true),
                    SilindiMi = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiSaglayicilar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Ekipler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Ad = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Aciklama = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    DavetKodu = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    OlusturanId = table.Column<int>(type: "integer", nullable: true),
                    GuncellemeTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    GuncelleyenId = table.Column<int>(type: "integer", nullable: true),
                    SilindiMi = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ekipler", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Ekler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IliskiliTur = table.Column<int>(type: "integer", nullable: false),
                    IliskiliId = table.Column<int>(type: "integer", nullable: false),
                    DosyaAdi = table.Column<string>(type: "character varying(260)", maxLength: 260, nullable: false),
                    Boyut = table.Column<long>(type: "bigint", nullable: false),
                    DepolamaYolu = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    OlusturanId = table.Column<int>(type: "integer", nullable: true),
                    GuncellemeTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    GuncelleyenId = table.Column<int>(type: "integer", nullable: true),
                    SilindiMi = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ekler", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "EtkinlikKayitlari",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    KullaniciId = table.Column<int>(type: "integer", nullable: true),
                    Islem = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    VarlikTuru = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    VarlikId = table.Column<int>(type: "integer", nullable: false),
                    EskiDeger = table.Column<string>(type: "text", nullable: true),
                    YeniDeger = table.Column<string>(type: "text", nullable: true),
                    Tarih = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EtkinlikKayitlari", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Kullanicilar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AdSoyad = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Eposta = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    KullaniciAdi = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SifreHash = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Unvan = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    SaatlikUcret = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    HaftalikKapasiteSaat = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    AktifMi = table.Column<bool>(type: "boolean", nullable: false),
                    Tema = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    SonEkipId = table.Column<int>(type: "integer", nullable: true),
                    BasarisizGirisSayisi = table.Column<int>(type: "integer", nullable: false),
                    KilitBitisTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    OlusturanId = table.Column<int>(type: "integer", nullable: true),
                    GuncellemeTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    GuncelleyenId = table.Column<int>(type: "integer", nullable: true),
                    SilindiMi = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Kullanicilar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Yetkiler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Kod = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Aciklama = table.Column<string>(type: "text", nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    OlusturanId = table.Column<int>(type: "integer", nullable: true),
                    GuncellemeTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    GuncelleyenId = table.Column<int>(type: "integer", nullable: true),
                    SilindiMi = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Yetkiler", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AltEkipler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    EkipId = table.Column<int>(type: "integer", nullable: false),
                    Ad = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    OlusturanId = table.Column<int>(type: "integer", nullable: true),
                    GuncellemeTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    GuncelleyenId = table.Column<int>(type: "integer", nullable: true),
                    SilindiMi = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AltEkipler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AltEkipler_Ekipler_EkipId",
                        column: x => x.EkipId,
                        principalTable: "Ekipler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Etiketler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    EkipId = table.Column<int>(type: "integer", nullable: false),
                    Ad = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Renk = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    OlusturanId = table.Column<int>(type: "integer", nullable: true),
                    GuncellemeTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    GuncelleyenId = table.Column<int>(type: "integer", nullable: true),
                    SilindiMi = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Etiketler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Etiketler_Ekipler_EkipId",
                        column: x => x.EkipId,
                        principalTable: "Ekipler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Roller",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    EkipId = table.Column<int>(type: "integer", nullable: false),
                    Ad = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Kapsam = table.Column<int>(type: "integer", nullable: false),
                    YoneticiRoluMu = table.Column<bool>(type: "boolean", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    OlusturanId = table.Column<int>(type: "integer", nullable: true),
                    GuncellemeTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    GuncelleyenId = table.Column<int>(type: "integer", nullable: true),
                    SilindiMi = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Roller", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Roller_Ekipler_EkipId",
                        column: x => x.EkipId,
                        principalTable: "Ekipler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Bildirimler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    KullaniciId = table.Column<int>(type: "integer", nullable: false),
                    Tur = table.Column<int>(type: "integer", nullable: false),
                    Baslik = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Mesaj = table.Column<string>(type: "text", nullable: true),
                    IliskiliTur = table.Column<int>(type: "integer", nullable: true),
                    IliskiliId = table.Column<int>(type: "integer", nullable: true),
                    OkunduMu = table.Column<bool>(type: "boolean", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    OlusturanId = table.Column<int>(type: "integer", nullable: true),
                    GuncellemeTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    GuncelleyenId = table.Column<int>(type: "integer", nullable: true),
                    SilindiMi = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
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
                name: "Portfoyler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    EkipId = table.Column<int>(type: "integer", nullable: false),
                    Ad = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Aciklama = table.Column<string>(type: "text", nullable: true),
                    SorumluId = table.Column<int>(type: "integer", nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    OlusturanId = table.Column<int>(type: "integer", nullable: true),
                    GuncellemeTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    GuncelleyenId = table.Column<int>(type: "integer", nullable: true),
                    SilindiMi = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Portfoyler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Portfoyler_Ekipler_EkipId",
                        column: x => x.EkipId,
                        principalTable: "Ekipler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Portfoyler_Kullanicilar_SorumluId",
                        column: x => x.SorumluId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EkipUyelikleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    EkipId = table.Column<int>(type: "integer", nullable: false),
                    KullaniciId = table.Column<int>(type: "integer", nullable: false),
                    RolId = table.Column<int>(type: "integer", nullable: true),
                    AltEkipId = table.Column<int>(type: "integer", nullable: true),
                    Durum = table.Column<int>(type: "integer", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    OlusturanId = table.Column<int>(type: "integer", nullable: true),
                    GuncellemeTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    GuncelleyenId = table.Column<int>(type: "integer", nullable: true),
                    SilindiMi = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EkipUyelikleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EkipUyelikleri_AltEkipler_AltEkipId",
                        column: x => x.AltEkipId,
                        principalTable: "AltEkipler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EkipUyelikleri_Ekipler_EkipId",
                        column: x => x.EkipId,
                        principalTable: "Ekipler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EkipUyelikleri_Kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EkipUyelikleri_Roller_RolId",
                        column: x => x.RolId,
                        principalTable: "Roller",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RolYetki",
                columns: table => new
                {
                    RollerId = table.Column<int>(type: "integer", nullable: false),
                    YetkilerId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RolYetki", x => new { x.RollerId, x.YetkilerId });
                    table.ForeignKey(
                        name: "FK_RolYetki_Roller_RollerId",
                        column: x => x.RollerId,
                        principalTable: "Roller",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RolYetki_Yetkiler_YetkilerId",
                        column: x => x.YetkilerId,
                        principalTable: "Yetkiler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Projeler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    EkipId = table.Column<int>(type: "integer", nullable: false),
                    Kod = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Ad = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Aciklama = table.Column<string>(type: "text", nullable: true),
                    PortfoyId = table.Column<int>(type: "integer", nullable: true),
                    SahibiId = table.Column<int>(type: "integer", nullable: true),
                    BaslangicTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    BitisTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    Butce = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    Durum = table.Column<int>(type: "integer", nullable: false),
                    Oncelik = table.Column<int>(type: "integer", nullable: false),
                    Renk = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    SablonMu = table.Column<bool>(type: "boolean", nullable: false),
                    ArsivMi = table.Column<bool>(type: "boolean", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    OlusturanId = table.Column<int>(type: "integer", nullable: true),
                    GuncellemeTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    GuncelleyenId = table.Column<int>(type: "integer", nullable: true),
                    SilindiMi = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Projeler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Projeler_Ekipler_EkipId",
                        column: x => x.EkipId,
                        principalTable: "Ekipler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Projeler_Kullanicilar_SahibiId",
                        column: x => x.SahibiId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Projeler_Portfoyler_PortfoyId",
                        column: x => x.PortfoyId,
                        principalTable: "Portfoyler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "IsAkisiDurumlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ProjeId = table.Column<int>(type: "integer", nullable: false),
                    Ad = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Sira = table.Column<int>(type: "integer", nullable: false),
                    Renk = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    KapanisDurumuMu = table.Column<bool>(type: "boolean", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    OlusturanId = table.Column<int>(type: "integer", nullable: true),
                    GuncellemeTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    GuncelleyenId = table.Column<int>(type: "integer", nullable: true),
                    SilindiMi = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IsAkisiDurumlari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IsAkisiDurumlari_Projeler_ProjeId",
                        column: x => x.ProjeId,
                        principalTable: "Projeler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Kilometretaslari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ProjeId = table.Column<int>(type: "integer", nullable: false),
                    Ad = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Tarih = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    TamamlandiMi = table.Column<bool>(type: "boolean", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    OlusturanId = table.Column<int>(type: "integer", nullable: true),
                    GuncellemeTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    GuncelleyenId = table.Column<int>(type: "integer", nullable: true),
                    SilindiMi = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Kilometretaslari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Kilometretaslari_Projeler_ProjeId",
                        column: x => x.ProjeId,
                        principalTable: "Projeler",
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
                    Tur = table.Column<int>(type: "integer", nullable: false),
                    Secenekler = table.Column<string>(type: "text", nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    OlusturanId = table.Column<int>(type: "integer", nullable: true),
                    GuncellemeTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    GuncelleyenId = table.Column<int>(type: "integer", nullable: true),
                    SilindiMi = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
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
                name: "ProjeUyeleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ProjeId = table.Column<int>(type: "integer", nullable: false),
                    KullaniciId = table.Column<int>(type: "integer", nullable: false),
                    ProjeRolu = table.Column<int>(type: "integer", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    OlusturanId = table.Column<int>(type: "integer", nullable: true),
                    GuncellemeTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    GuncelleyenId = table.Column<int>(type: "integer", nullable: true),
                    SilindiMi = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjeUyeleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjeUyeleri_Kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProjeUyeleri_Projeler_ProjeId",
                        column: x => x.ProjeId,
                        principalTable: "Projeler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Gorevler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ProjeId = table.Column<int>(type: "integer", nullable: false),
                    UstGorevId = table.Column<int>(type: "integer", nullable: true),
                    Baslik = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Aciklama = table.Column<string>(type: "text", nullable: true),
                    DurumId = table.Column<int>(type: "integer", nullable: true),
                    Oncelik = table.Column<int>(type: "integer", nullable: false),
                    AtananId = table.Column<int>(type: "integer", nullable: true),
                    BaslangicTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    BitisTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    TahminiSaat = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: true),
                    GerceklesenSaat = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: true),
                    IlerlemeYuzde = table.Column<int>(type: "integer", nullable: false),
                    Sira = table.Column<int>(type: "integer", nullable: false),
                    StoryPoint = table.Column<int>(type: "integer", nullable: true),
                    KilometretasiMi = table.Column<bool>(type: "boolean", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    OlusturanId = table.Column<int>(type: "integer", nullable: true),
                    GuncellemeTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    GuncelleyenId = table.Column<int>(type: "integer", nullable: true),
                    SilindiMi = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Gorevler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Gorevler_Gorevler_UstGorevId",
                        column: x => x.UstGorevId,
                        principalTable: "Gorevler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Gorevler_IsAkisiDurumlari_DurumId",
                        column: x => x.DurumId,
                        principalTable: "IsAkisiDurumlari",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Gorevler_Kullanicilar_AtananId",
                        column: x => x.AtananId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Gorevler_Projeler_ProjeId",
                        column: x => x.ProjeId,
                        principalTable: "Projeler",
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
                    Tur = table.Column<int>(type: "integer", nullable: false),
                    GecikmeGun = table.Column<int>(type: "integer", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    OlusturanId = table.Column<int>(type: "integer", nullable: true),
                    GuncellemeTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    GuncelleyenId = table.Column<int>(type: "integer", nullable: true),
                    SilindiMi = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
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
                name: "GorevEtiket",
                columns: table => new
                {
                    EtiketlerId = table.Column<int>(type: "integer", nullable: false),
                    GorevlerId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GorevEtiket", x => new { x.EtiketlerId, x.GorevlerId });
                    table.ForeignKey(
                        name: "FK_GorevEtiket_Etiketler_EtiketlerId",
                        column: x => x.EtiketlerId,
                        principalTable: "Etiketler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GorevEtiket_Gorevler_GorevlerId",
                        column: x => x.GorevlerId,
                        principalTable: "Gorevler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "KontrolListesiMaddeleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    GorevId = table.Column<int>(type: "integer", nullable: false),
                    Metin = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    TamamlandiMi = table.Column<bool>(type: "boolean", nullable: false),
                    Sira = table.Column<int>(type: "integer", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    OlusturanId = table.Column<int>(type: "integer", nullable: true),
                    GuncellemeTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    GuncelleyenId = table.Column<int>(type: "integer", nullable: true),
                    SilindiMi = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KontrolListesiMaddeleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KontrolListesiMaddeleri_Gorevler_GorevId",
                        column: x => x.GorevId,
                        principalTable: "Gorevler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OzelAlanDegerleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    OzelAlanId = table.Column<int>(type: "integer", nullable: false),
                    GorevId = table.Column<int>(type: "integer", nullable: false),
                    Deger = table.Column<string>(type: "text", nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    OlusturanId = table.Column<int>(type: "integer", nullable: true),
                    GuncellemeTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    GuncelleyenId = table.Column<int>(type: "integer", nullable: true),
                    SilindiMi = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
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

            migrationBuilder.CreateTable(
                name: "Yorumlar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    GorevId = table.Column<int>(type: "integer", nullable: false),
                    KullaniciId = table.Column<int>(type: "integer", nullable: false),
                    Icerik = table.Column<string>(type: "text", nullable: false),
                    AiUrettiMi = table.Column<bool>(type: "boolean", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    OlusturanId = table.Column<int>(type: "integer", nullable: true),
                    GuncellemeTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    GuncelleyenId = table.Column<int>(type: "integer", nullable: true),
                    SilindiMi = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Yorumlar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Yorumlar_Gorevler_GorevId",
                        column: x => x.GorevId,
                        principalTable: "Gorevler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Yorumlar_Kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanicilar",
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
                    Baslangic = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    Bitis = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    SureDakika = table.Column<int>(type: "integer", nullable: false),
                    Aciklama = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    FaturalandirilabilirMi = table.Column<bool>(type: "boolean", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    OlusturanId = table.Column<int>(type: "integer", nullable: true),
                    GuncellemeTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    GuncelleyenId = table.Column<int>(type: "integer", nullable: true),
                    SilindiMi = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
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

            migrationBuilder.CreateIndex(
                name: "IX_AiIstekKayitlari_KullaniciId_Tarih",
                table: "AiIstekKayitlari",
                columns: new[] { "KullaniciId", "Tarih" });

            migrationBuilder.CreateIndex(
                name: "IX_AiPromptSablonlari_Kod_Surum",
                table: "AiPromptSablonlari",
                columns: new[] { "Kod", "Surum" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AltEkipler_EkipId",
                table: "AltEkipler",
                column: "EkipId");

            migrationBuilder.CreateIndex(
                name: "IX_Bildirimler_KullaniciId_OkunduMu",
                table: "Bildirimler",
                columns: new[] { "KullaniciId", "OkunduMu" });

            migrationBuilder.CreateIndex(
                name: "IX_Ekipler_DavetKodu",
                table: "Ekipler",
                column: "DavetKodu",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EkipUyelikleri_AltEkipId",
                table: "EkipUyelikleri",
                column: "AltEkipId");

            migrationBuilder.CreateIndex(
                name: "IX_EkipUyelikleri_EkipId_KullaniciId",
                table: "EkipUyelikleri",
                columns: new[] { "EkipId", "KullaniciId" },
                unique: true,
                filter: "\"SilindiMi\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_EkipUyelikleri_KullaniciId",
                table: "EkipUyelikleri",
                column: "KullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_EkipUyelikleri_RolId",
                table: "EkipUyelikleri",
                column: "RolId");

            migrationBuilder.CreateIndex(
                name: "IX_Ekler_IliskiliTur_IliskiliId",
                table: "Ekler",
                columns: new[] { "IliskiliTur", "IliskiliId" });

            migrationBuilder.CreateIndex(
                name: "IX_Etiketler_EkipId",
                table: "Etiketler",
                column: "EkipId");

            migrationBuilder.CreateIndex(
                name: "IX_EtkinlikKayitlari_VarlikTuru_VarlikId",
                table: "EtkinlikKayitlari",
                columns: new[] { "VarlikTuru", "VarlikId" });

            migrationBuilder.CreateIndex(
                name: "IX_GorevBagimliliklari_OncekiGorevId",
                table: "GorevBagimliliklari",
                column: "OncekiGorevId");

            migrationBuilder.CreateIndex(
                name: "IX_GorevBagimliliklari_SonrakiGorevId",
                table: "GorevBagimliliklari",
                column: "SonrakiGorevId");

            migrationBuilder.CreateIndex(
                name: "IX_GorevEtiket_GorevlerId",
                table: "GorevEtiket",
                column: "GorevlerId");

            migrationBuilder.CreateIndex(
                name: "IX_Gorevler_AtananId",
                table: "Gorevler",
                column: "AtananId");

            migrationBuilder.CreateIndex(
                name: "IX_Gorevler_DurumId",
                table: "Gorevler",
                column: "DurumId");

            migrationBuilder.CreateIndex(
                name: "IX_Gorevler_ProjeId_DurumId",
                table: "Gorevler",
                columns: new[] { "ProjeId", "DurumId" });

            migrationBuilder.CreateIndex(
                name: "IX_Gorevler_UstGorevId",
                table: "Gorevler",
                column: "UstGorevId");

            migrationBuilder.CreateIndex(
                name: "IX_IsAkisiDurumlari_ProjeId",
                table: "IsAkisiDurumlari",
                column: "ProjeId");

            migrationBuilder.CreateIndex(
                name: "IX_Kilometretaslari_ProjeId",
                table: "Kilometretaslari",
                column: "ProjeId");

            migrationBuilder.CreateIndex(
                name: "IX_KontrolListesiMaddeleri_GorevId",
                table: "KontrolListesiMaddeleri",
                column: "GorevId");

            migrationBuilder.CreateIndex(
                name: "IX_Kullanicilar_Eposta",
                table: "Kullanicilar",
                column: "Eposta",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Kullanicilar_KullaniciAdi",
                table: "Kullanicilar",
                column: "KullaniciAdi",
                unique: true);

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
                name: "IX_Portfoyler_EkipId",
                table: "Portfoyler",
                column: "EkipId");

            migrationBuilder.CreateIndex(
                name: "IX_Portfoyler_SorumluId",
                table: "Portfoyler",
                column: "SorumluId");

            migrationBuilder.CreateIndex(
                name: "IX_Projeler_EkipId_Kod",
                table: "Projeler",
                columns: new[] { "EkipId", "Kod" },
                unique: true,
                filter: "\"SilindiMi\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_Projeler_PortfoyId",
                table: "Projeler",
                column: "PortfoyId");

            migrationBuilder.CreateIndex(
                name: "IX_Projeler_SahibiId",
                table: "Projeler",
                column: "SahibiId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjeUyeleri_KullaniciId",
                table: "ProjeUyeleri",
                column: "KullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjeUyeleri_ProjeId_KullaniciId",
                table: "ProjeUyeleri",
                columns: new[] { "ProjeId", "KullaniciId" },
                unique: true,
                filter: "\"SilindiMi\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_Roller_EkipId_Ad",
                table: "Roller",
                columns: new[] { "EkipId", "Ad" },
                unique: true,
                filter: "\"SilindiMi\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_RolYetki_YetkilerId",
                table: "RolYetki",
                column: "YetkilerId");

            migrationBuilder.CreateIndex(
                name: "IX_Yetkiler_Kod",
                table: "Yetkiler",
                column: "Kod",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Yorumlar_GorevId",
                table: "Yorumlar",
                column: "GorevId");

            migrationBuilder.CreateIndex(
                name: "IX_Yorumlar_KullaniciId",
                table: "Yorumlar",
                column: "KullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_ZamanKayitlari_GorevId",
                table: "ZamanKayitlari",
                column: "GorevId");

            migrationBuilder.CreateIndex(
                name: "IX_ZamanKayitlari_KullaniciId",
                table: "ZamanKayitlari",
                column: "KullaniciId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AiIstekKayitlari");

            migrationBuilder.DropTable(
                name: "AiKotalari");

            migrationBuilder.DropTable(
                name: "AiOnerileri");

            migrationBuilder.DropTable(
                name: "AiPromptSablonlari");

            migrationBuilder.DropTable(
                name: "AiSaglayicilar");

            migrationBuilder.DropTable(
                name: "Bildirimler");

            migrationBuilder.DropTable(
                name: "EkipUyelikleri");

            migrationBuilder.DropTable(
                name: "Ekler");

            migrationBuilder.DropTable(
                name: "EtkinlikKayitlari");

            migrationBuilder.DropTable(
                name: "GorevBagimliliklari");

            migrationBuilder.DropTable(
                name: "GorevEtiket");

            migrationBuilder.DropTable(
                name: "Kilometretaslari");

            migrationBuilder.DropTable(
                name: "KontrolListesiMaddeleri");

            migrationBuilder.DropTable(
                name: "OzelAlanDegerleri");

            migrationBuilder.DropTable(
                name: "ProjeUyeleri");

            migrationBuilder.DropTable(
                name: "RolYetki");

            migrationBuilder.DropTable(
                name: "Yorumlar");

            migrationBuilder.DropTable(
                name: "ZamanKayitlari");

            migrationBuilder.DropTable(
                name: "AltEkipler");

            migrationBuilder.DropTable(
                name: "Etiketler");

            migrationBuilder.DropTable(
                name: "OzelAlanlar");

            migrationBuilder.DropTable(
                name: "Roller");

            migrationBuilder.DropTable(
                name: "Yetkiler");

            migrationBuilder.DropTable(
                name: "Gorevler");

            migrationBuilder.DropTable(
                name: "IsAkisiDurumlari");

            migrationBuilder.DropTable(
                name: "Projeler");

            migrationBuilder.DropTable(
                name: "Portfoyler");

            migrationBuilder.DropTable(
                name: "Ekipler");

            migrationBuilder.DropTable(
                name: "Kullanicilar");
        }
    }
}
