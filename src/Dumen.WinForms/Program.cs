using System.IO;
using DevExpress.AIIntegration;
using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using Dumen.AI;
using Dumen.Application.Oturum;
using Dumen.Application.Servisler;
using Dumen.Infrastructure;
using Dumen.Infrastructure.Dosyalar;
using Dumen.WinForms.Formlar;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using WinApp = System.Windows.Forms.Application;

namespace Dumen.WinForms;

internal static class Program
{
    public static IServiceProvider Servisler { get; private set; } = null!;

    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Marka.VarsayilanSimgeyiAyarla();
        WindowsFormsSettings.SetDPIAware();
        WindowsFormsSettings.DefaultFont = new Font("Segoe UI", 9);

        var logKlasoru = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Dumen", "log");
        Log.Logger = new LoggerConfiguration()
            .WriteTo.File(Path.Combine(logKlasoru, "dumen-.log"), rollingInterval: RollingInterval.Day)
            .CreateLogger();

        WinApp.ThreadException += (_, e) => HataGoster(e.Exception);

        try
        {
            using var host = HostOlustur();
            Servisler = host.Services;

            var ayar = host.Services.GetRequiredService<IConfiguration>();
            Temalar.Uygula(ayar["Arayuz:Tema"]); // giriş ekranı için; girişten sonra kullanıcının kendi teması uygulanır

            // DevExpress AI bileşenleri (Chat, metin asistanı, Smart Paste) bu istemciyi kullanır
            if (ayar.GetValue("Ai:Etkin", true))
                AIExtensionsContainerDesktop.Default.RegisterChatClient(
                    host.Services.GetRequiredService<DumenAsistanIstemcisi>());

            if (!VeritabaniniHazirla(host.Services)) return;

            // Giriş → (ekibi yoksa) Ekip kur / Koda katıl. "Çıkış yap" giriş ekranına döner.
            while (true)
            {
                using (var giris = ActivatorUtilities.CreateInstance<GirisFormu>(host.Services))
                    if (giris.ShowDialog() != DialogResult.OK) return;
                if (host.Services.GetRequiredService<IOturum>().EkipId is not null) break;
                using var ekip = ActivatorUtilities.CreateInstance<EkipBaslangicFormu>(host.Services, true);
                var sonuc = ekip.ShowDialog();
                if (sonuc == DialogResult.OK) break;
                host.Services.GetRequiredService<MasaustuOturum>().Kapat();
                if (sonuc != DialogResult.Abort) return;
            }

            var kayitliTema = Task.Run(() => host.Services.GetRequiredService<IAyarServisi>().TemaGetirAsync())
                .GetAwaiter().GetResult();
            Temalar.Uygula(kayitliTema ?? ayar["Arayuz:Tema"]);

            // Ekip değiştirilince ana pencere yeni ekiple yeniden açılır
            bool yeniden;
            do
            {
                if (host.Services.GetRequiredService<IOturum>().EkipId is null)
                {
                    // Son ekibinden ayrıldı: yeniden ekip kur / koda katıl
                    using var ekip = ActivatorUtilities.CreateInstance<EkipBaslangicFormu>(host.Services, true);
                    if (ekip.ShowDialog() != DialogResult.OK) return;
                }
                var ana = ActivatorUtilities.CreateInstance<AnaForm>(host.Services);
                WinApp.Run(ana);
                yeniden = ana.YenidenAc;
                ana.Dispose();
            } while (yeniden);
        }
        catch (BaglantiYokException ex)
        {
            XtraMessageBox.Show(ex.Message, "Dümen", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Uygulama beklenmedik şekilde kapandı");
            HataGoster(ex);
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }

    private static IHost HostOlustur()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile("appsettings.Local.json", optional: true);
        builder.Services.AddSerilog();

        var baglanti = builder.Configuration.GetConnectionString("Dumen");
        if (string.IsNullOrWhiteSpace(baglanti))
            throw new BaglantiYokException();
        builder.Services.AddDumenAltyapi(baglanti);
        builder.Services.AddDumenDosyaDeposu(DepoAyari.Olustur(
            builder.Configuration["Supabase:Adres"], builder.Configuration["Supabase:Anahtar"], baglanti));
        builder.Services.Configure<AiAyarlari>(builder.Configuration.GetSection(AiAyarlari.Bolum));
        builder.Services.AddSingleton<IAsistanAyarDeposu, Arayuz.AsistanAyarDeposu>();
        builder.Services.AddSingleton<IAsistanOnayi, Arayuz.AsistanOnayi>();
        builder.Services.AddDumenAI();
        return builder.Build();
    }

    private static bool VeritabaniniHazirla(IServiceProvider sp)
    {
        try
        {
            var hazirlayici = sp.GetRequiredService<IVeritabaniHazirlayici>();
            Task.Run(() => hazirlayici.HazirlaAsync()).GetAwaiter().GetResult();
            return true;
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Veritabanı hazırlanamadı");
            XtraMessageBox.Show(
                "Veritabanına bağlanılamadı. İnternet bağlantını ve appsettings.Local.json içindeki bağlantı adresini kontrol et. " +
                "Supabase projesi bir haftadır kullanılmadıysa duraklatılmış olabilir, Supabase panelinden yeniden başlatman yeterli.\n\n" +
                ex.GetBaseException().Message,
                "Dümen", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
    }

    private sealed class BaglantiYokException() : Exception(
        "Veritabanı bağlantı adresi bulunamadı.\n\n" +
        "src\\Dumen.WinForms klasöründe appsettings.Local.json dosyası oluşturup içine Supabase bağlantı adresini yazın:\n" +
        "{ \"ConnectionStrings\": { \"Dumen\": \"Host=...;Password=...\" } }\n\n" +
        "Adresi ekip yöneticinizden alabilirsiniz.");

    public static void HataGoster(Exception ex)
    {
        Log.Error(ex, "İşlenmeyen hata");
        var mesaj = ex is Application.Oturum.YetkiYokException or ArgumentException
            ? ex.Message
            : "Beklenmeyen bir hata oluştu:\n" + ex.GetBaseException().Message;
        XtraMessageBox.Show(mesaj, "Dümen", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}
