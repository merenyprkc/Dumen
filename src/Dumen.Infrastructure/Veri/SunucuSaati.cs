using Microsoft.EntityFrameworkCore;

namespace Dumen.Infrastructure.Veri;

/// <summary>Kilit ve deneme sınırları için veritabanı sunucusunun saati (UTC). Bilgisayarın saatini değiştirmek kilidi açmasın.</summary>
internal static class SunucuSaati
{
    public static async Task<DateTime> GetirAsync(DumenDbContext db, CancellationToken ct) => db.Database.IsRelational()
        ? (await db.Database.SqlQuery<DateTime>($"SELECT now() AT TIME ZONE 'utc' AS \"Value\"").ToListAsync(ct)).Single()
        : DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);
}
