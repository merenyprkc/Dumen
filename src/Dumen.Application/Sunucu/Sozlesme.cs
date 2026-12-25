using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;

namespace Dumen.Application.Sunucu;

/// <summary>Giriş yapmadan çağrılabilir (giriş, kayıt ve şifre sıfırlama).</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class GirisGerekmezAttribute : Attribute;

/// <summary>Seçili ekipten çıkarılmış olsa bile çağrılabilir (ekip seçme, kurma, katılma, hesap ayarları).</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class EkipGerekmezAttribute : Attribute;

/// <summary>
/// Masaüstü uygulaması ile sunucunun anlaştığı kurallar. Her çağrı POST /api/{servis}/{metot} adresine gider,
/// parametreler JSON nesnesi olarak gönderilir. Listede olmayan servis dışarıdan çağrılamaz.
/// </summary>
public static class Sozlesme
{
    public const string EkipBasligi = "X-Dumen-Ekip";

    public static readonly IReadOnlyList<Type> Servisler =
    [
        typeof(IKimlikServisi), typeof(IOturumServisi), typeof(IEkipServisi), typeof(IProjeServisi), typeof(IGorevServisi),
        typeof(IGorevDetayServisi), typeof(IAyarServisi), typeof(IPanelServisi), typeof(ITakvimServisi), typeof(IRaporServisi),
        typeof(IOrnekVeriServisi), typeof(IEkKayitServisi),
    ];

    /// <summary>IProjeServisi → "ProjeServisi"</summary>
    public static string ServisAdi(Type arayuz) => arayuz.Name[1..];

    public static readonly JsonSerializerOptions Json = JsonOlustur();

    private static JsonSerializerOptions JsonOlustur()
    {
        var o = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            IgnoreReadOnlyProperties = true, // hesaplanan alanlar (ör. GeciktiMi) karşı tarafta yeniden hesaplanır
            RespectNullableAnnotations = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        };
        o.Converters.Add(new YerelTarih());
        o.MakeReadOnly(populateMissingResolver: true);
        return o;
    }

    /// <summary>Tarihler her yerde yerel saat olarak tutulur; saat dilimi eklenmeden, olduğu gibi gönderilir.</summary>
    private sealed class YerelTarih : JsonConverter<DateTime>
    {
        private const string Bicim = "yyyy-MM-ddTHH:mm:ss.fffffff";

        public override DateTime Read(ref Utf8JsonReader r, Type tur, JsonSerializerOptions o) =>
            DateTime.TryParseExact(r.GetString(), Bicim, CultureInfo.InvariantCulture, DateTimeStyles.None, out var t)
                ? t : throw new JsonException("Tarih biçimi geçersiz.");

        public override void Write(Utf8JsonWriter w, DateTime t, JsonSerializerOptions o) =>
            w.WriteStringValue(t.ToString(Bicim, CultureInfo.InvariantCulture));
    }
}

/// <summary>Başarılı çağrının cevabı.</summary>
/// <param name="Sonuc">Metodun döndürdüğü değer.</param>
/// <param name="Oturum">Çağrı oturumu değiştirdiyse (giriş, ekip değiştirme, rol değişimi) yeni hali.</param>
/// <param name="Anahtar">Yalnızca giriş ve kayıtta: sonraki isteklerde gönderilecek oturum anahtarı.</param>
public sealed record SunucuCevabi(JsonElement? Sonuc = null, OturumBilgisi? Oturum = null, string? Anahtar = null);

public enum HataTuru { Beklenmeyen, Gecersiz, IslemYapilamadi, YetkiYok, OturumYok, HazirDegil }

public sealed record SunucuHatasi(HataTuru Tur, string Mesaj, string? YetkiKodu = null);
