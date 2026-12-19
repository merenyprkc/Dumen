using Npgsql;

namespace Dumen.Infrastructure.Veri;

/// <summary>
/// Supabase'e bağlanırken sunucunun kimliğini doğrular: sertifika Supabase'in kök sertifikasıyla imzalı ve adres aynı
/// olmalıdır. Böylece ağda araya giren biri kendini veritabanı gibi gösterip şifreyi alamaz.
/// </summary>
public static class BaglantiGuvenligi
{
    public const string SertifikaDosyasi = "supabase-ca.crt";

    public static string Uygula(string baglantiDizesi)
    {
        var b = new NpgsqlConnectionStringBuilder(baglantiDizesi);
        if (b.Host is not { } adres || !(adres.EndsWith(".supabase.com", StringComparison.OrdinalIgnoreCase)
                                         || adres.EndsWith(".supabase.co", StringComparison.OrdinalIgnoreCase)))
            return baglantiDizesi;
        b.Remove("Trust Server Certificate");
        b.SslMode = SslMode.VerifyFull;
        b.RootCertificate = Path.Combine(AppContext.BaseDirectory, SertifikaDosyasi);
        return b.ConnectionString;
    }
}
