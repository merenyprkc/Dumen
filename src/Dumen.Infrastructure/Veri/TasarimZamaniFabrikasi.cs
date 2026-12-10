using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Dumen.Infrastructure.Veri;

/// <summary>
/// "dotnet ef migrations add" komutu için. Uygulama çalışırken kullanılmaz.
/// Bağlantı dizesi DUMEN_DB ortam değişkeninden okunabilir.
/// </summary>
public sealed class TasarimZamaniFabrikasi : IDesignTimeDbContextFactory<DumenDbContext>
{
    public const string VarsayilanBaglanti =
        @"Server=localhost\SQLEXPRESS;Database=Dumen;Trusted_Connection=True;TrustServerCertificate=True";

    public DumenDbContext CreateDbContext(string[] args)
    {
        var baglanti = Environment.GetEnvironmentVariable("DUMEN_DB") ?? VarsayilanBaglanti;
        var options = new DbContextOptionsBuilder<DumenDbContext>().UseSqlServer(baglanti).Options;
        return new DumenDbContext(options);
    }
}
