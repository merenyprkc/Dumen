using Dumen.Application.Dto;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Domain.Varliklar;
using Dumen.Infrastructure.Dosyalar;
using Dumen.Infrastructure.Servisler;
using Dumen.Infrastructure.Veri;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Dumen.Tests;

/// <summary>E-posta göndermez, gönderilecek kodları saklar.</summary>
internal sealed class SahteEposta : IEpostaGonderici
{
    public bool Hazir { get; set; } = true;
    public List<(string Adres, string Kod)> Gidenler { get; } = [];
    public Task SifreKoduGonderAsync(string eposta, string kod, int gecerlilikDakika)
    {
        Gidenler.Add((eposta, kod));
        return Task.CompletedTask;
    }
}

/// <summary>
/// Bellek içi veritabanı ve oturum. Varsayılan olarak "ben" hesabıyla giriş yapılmış ve "Test ekibi" kurulmuş olur
/// (ben = Yönetici). Diğer kişiler gerçek akışla eklenir: kaydolur, davet koduyla katılır, ben onaylarım.
/// </summary>
internal sealed class TestOrtami
{
    public const string Sifre = "Sifre123!";
    public static readonly IPasswordHasher<Kullanici> Hasher = new PasswordHasher<Kullanici>();

    private sealed class Fabrika(DbContextOptions<DumenDbContext> o, IOturum oturum) : IDbContextFactory<DumenDbContext>
    {
        public DumenDbContext CreateDbContext() => new(o, oturum);
    }

    public MasaustuOturum Oturum { get; } = new();
    public IDbContextFactory<DumenDbContext> Db { get; }
    public SahteEposta Eposta { get; } = new();
    public KimlikServisi Kimlik => new(Db, Hasher, Oturum, Eposta);
    public EkipServisi Ekip => new(Db, Oturum);
    public IDosyaDeposu Depo { get; set; } = new KapaliDepo();
    public ProjeServisi Projeler => new(Db, Oturum, Depo);
    public GorevServisi Gorevler => new(Db, Oturum);
    public GorevDetayServisi Detay => new(Db, Oturum);
    public PanelServisi Panel => new(Db, Oturum);
    public TakvimServisi Takvim => new(Db, Oturum);
    public RaporServisi Rapor => new(Db, Oturum);
    public OrnekVeriServisi OrnekVeri => new(Db, Oturum);

    public int Ben { get; private set; }
    public string DavetKodu { get; private set; } = "";

    private TestOrtami()
    {
        var options = new DbContextOptionsBuilder<DumenDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .AddInterceptors(new DenetimInterceptor(Oturum))
            .Options;
        Db = new Fabrika(options, Oturum);
    }

    public static async Task<TestOrtami> HazirlaAsync(bool ekipKur = true)
    {
        var t = new TestOrtami();
        await new VeritabaniHazirlayici(t.Db, NullLogger<VeritabaniHazirlayici>.Instance).HazirlaAsync();
        var k = await t.Kimlik.KaydolAsync(new KayitDto("Eren Test", "ben@test.com", "ben", Sifre));
        k.Basarili.ShouldBeTrue(k.Hata);
        t.Ben = k.KullaniciId!.Value;
        if (ekipKur)
        {
            await t.Ekip.KurAsync("Test ekibi");
            t.DavetKodu = (await t.Ekip.GetirAsync()).DavetKodu;
        }
        return t;
    }

    /// <summary>Yeni kişi kaydolur, ekibe katılma isteği gönderir; ben onaylarım. Sonunda oturum yine bendedir.</summary>
    public async Task<int> KisiEkleAsync(string kullaniciAdi, string adSoyad, string rolAdi = "Üye", string? altEkip = null)
    {
        var k = await Kimlik.KaydolAsync(new KayitDto(adSoyad, $"{kullaniciAdi}@test.com", kullaniciAdi, Sifre));
        k.Basarili.ShouldBeTrue(k.Hata);
        await Ekip.KatilAsync(DavetKodu);
        await GirisAsync("ben");

        var ekip = await Ekip.GetirAsync();
        var istek = ekip.Istekler.Single(i => i.AdSoyad == adSoyad);
        int? altId = null;
        if (altEkip is not null)
            altId = ekip.AltEkipler.FirstOrDefault(a => a.Ad == altEkip)?.Id ?? await Ekip.AltEkipKaydetAsync(0, altEkip);
        await Ekip.IstegiYanitlaAsync(istek.UyelikId, true, ekip.Roller.Single(r => r.Ad == rolAdi).Id, altId);
        return k.KullaniciId!.Value;
    }

    public async Task GirisAsync(string kullaniciAdi)
    {
        Oturum.Kapat();
        var s = await Kimlik.GirisYapAsync(kullaniciAdi, Sifre);
        s.Basarili.ShouldBeTrue(s.Hata);
    }
}
