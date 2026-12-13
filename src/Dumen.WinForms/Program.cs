using System.IO;
using DevExpress.AIIntegration;
using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using Dumen.AI;
using Dumen.Application.Servisler;
using Dumen.Infrastructure;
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

            using var giris = ActivatorUtilities.CreateInstance<GirisFormu>(host.Services);
            if (giris.ShowDialog() != DialogResult.OK) return;

            var kayitliTema = Task.Run(() => host.Services.GetRequiredService<IAyarServisi>().TemaGetirAsync())
                .GetAwaiter().GetResult();
            Temalar.Uygula(kayitliTema ?? ayar["Arayuz:Tema"]);

            WinApp.Run(ActivatorUtilities.CreateInstance<AnaForm>(host.Services));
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

        var baglanti = builder.Configuration.GetConnectionString("Dumen")
            ?? throw new InvalidOperationException("appsettings.json içinde 'Dumen' bağlantı dizesi yok.");
        builder.Services.AddDumenAltyapi(baglanti);
        builder.Services.Configure<AiAyarlari>(builder.Configuration.GetSection(AiAyarlari.Bolum));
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
                "Veritabanına bağlanılamadı. SQL Server Express'in kurulu ve çalışır olduğundan, " +
                "appsettings.json içindeki bağlantı dizesinin doğru olduğundan emin olun.\n\n" + ex.GetBaseException().Message,
                "Dümen", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
    }

    public static void HataGoster(Exception ex)
    {
        Log.Error(ex, "İşlenmeyen hata");
        var mesaj = ex is Application.Oturum.YetkiYokException or ArgumentException
            ? ex.Message
            : "Beklenmeyen bir hata oluştu:\n" + ex.GetBaseException().Message;
        XtraMessageBox.Show(mesaj, "Dümen", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}
