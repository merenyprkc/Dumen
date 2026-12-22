using Dumen.Application.Servisler;
using SkiaSharp;

namespace Dumen.Infrastructure.Dosyalar;

/// <summary>
/// Resmi en uzun kenarı <see cref="EnBuyukKenar"/> pikseli geçmeyecek şekilde küçültür ve WebP'ye çevirir.
/// Telefon fotoğrafları 4-8 MB'tan genelde 300-600 KB'a iner; Supabase'in ücretsiz alanı böylece uzun süre yeter.
/// </summary>
public sealed class ResimDonusturucu : IResimDonusturucu
{
    public const int EnBuyukKenar = 2048;
    public const int Kalite = 80;

    public byte[]? WebpYap(byte[] resim)
    {
        try
        {
            using var codec = SKCodec.Create(new SKMemoryStream(resim));
            if (codec is null) return null;
            using var ham = SKBitmap.Decode(codec);
            if (ham is null) return null;

            // Telefon fotoğrafları yan duruyorsa EXIF yönüne göre çevrilir
            using var duz = Dondur(ham, codec.EncodedOrigin);
            var oran = Math.Min(1.0, (double)EnBuyukKenar / Math.Max(duz.Width, duz.Height));
            using var kucuk = oran < 1
                ? duz.Resize(new SKImageInfo((int)Math.Round(duz.Width * oran), (int)Math.Round(duz.Height * oran)),
                    new SKSamplingOptions(SKCubicResampler.Mitchell))
                : null;
            using var goruntu = SKImage.FromBitmap(kucuk ?? duz);
            using var veri = goruntu.Encode(SKEncodedImageFormat.Webp, Kalite);
            return veri?.ToArray();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            return null;
        }
    }

    private static SKBitmap Dondur(SKBitmap kaynak, SKEncodedOrigin yon)
    {
        if (yon is SKEncodedOrigin.TopLeft or SKEncodedOrigin.Default) return kaynak.Copy();
        var yanMi = yon is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        var hedef = new SKBitmap(yanMi ? kaynak.Height : kaynak.Width, yanMi ? kaynak.Width : kaynak.Height);
        using var c = new SKCanvas(hedef);
        var (w, h) = (hedef.Width, hedef.Height);
        switch (yon)
        {
            case SKEncodedOrigin.TopRight: c.Scale(-1, 1, w / 2f, 0); break;
            case SKEncodedOrigin.BottomRight: c.RotateDegrees(180, w / 2f, h / 2f); break;
            case SKEncodedOrigin.BottomLeft: c.Scale(1, -1, 0, h / 2f); break;
            case SKEncodedOrigin.LeftTop: c.RotateDegrees(90); c.Scale(1, -1); break;
            case SKEncodedOrigin.RightTop: c.Translate(w, 0); c.RotateDegrees(90); break;
            case SKEncodedOrigin.RightBottom: c.Translate(w, h); c.RotateDegrees(90); c.Scale(-1, 1); break;
            case SKEncodedOrigin.LeftBottom: c.Translate(0, h); c.RotateDegrees(270); break;
        }
        c.DrawBitmap(kaynak, 0, 0);
        return hedef;
    }
}
