using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Dumen.Infrastructure.Veri;

/// <summary>
/// "dotnet ef migrations add" komutu için. Uygulama çalışırken kullanılmaz.
/// Migration oluşturmak veritabanına bağlanmayı gerektirmez; bağlantı dizesi DUMEN_DB ortam değişkeninden okunabilir.
/// </summary>
public sealed class TasarimZamaniFabrikasi : IDesignTimeDbContextFactory<DumenDbContext>
{
    public const string VarsayilanBaglanti = "Host=localhost;Database=dumen;Username=postgres";

    public DumenDbContext CreateDbContext(string[] args)
    {
        var baglanti = Environment.GetEnvironmentVariable("DUMEN_DB") ?? VarsayilanBaglanti;
        var options = new DbContextOptionsBuilder<DumenDbContext>().UseNpgsql(baglanti).Options;
        return new DumenDbContext(options);
    }
}
