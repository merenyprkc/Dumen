using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Infrastructure.Veri;
using Microsoft.EntityFrameworkCore;

namespace Dumen.Infrastructure.Servisler;

/// <summary>Kullanıcıya özel arayüz ayarları (şimdilik tema).</summary>
public sealed class AyarServisi(IDbContextFactory<DumenDbContext> fabrika, IOturum oturum) : IAyarServisi
{
    public async Task<string?> TemaGetirAsync(CancellationToken ct = default)
    {
        var id = oturum.KullaniciId ?? throw new InvalidOperationException("Oturum açık değil.");
        await using var db = await fabrika.CreateDbContextAsync(ct);
        return await db.Kullanicilar.AsNoTracking().Where(k => k.Id == id).Select(k => k.Tema).SingleOrDefaultAsync(ct);
    }

    public async Task TemaKaydetAsync(string tema, CancellationToken ct = default)
    {
        var id = oturum.KullaniciId ?? throw new InvalidOperationException("Oturum açık değil.");
        await using var db = await fabrika.CreateDbContextAsync(ct);
        var kullanici = await db.Kullanicilar.SingleAsync(k => k.Id == id, ct);
        kullanici.Tema = tema;
        await db.SaveChangesAsync(ct);
    }
}
