using Dumen.Application.Dto;

namespace Dumen.Application.Servisler;

public interface IKimlikServisi
{
    /// <summary>Başarılıysa oturumu başlatır. Hatalı girişlerde hesap kilitlenir.</summary>
    Task<GirisSonucu> GirisYapAsync(string kullaniciAdi, string sifre, CancellationToken ct = default);
    Task<GirisSonucu> WindowsIleGirisYapAsync(string windowsHesabi, CancellationToken ct = default);
    Task SifreDegistirAsync(string eskiSifre, string yeniSifre, CancellationToken ct = default);
}

public interface IProjeServisi
{
    Task<IReadOnlyList<ProjeOzetDto>> ListeleAsync(bool arsivDahil = false, CancellationToken ct = default);
    Task<ProjeDetayDto?> GetirAsync(int id, CancellationToken ct = default);
    Task<int> KaydetAsync(ProjeKaydetDto dto, CancellationToken ct = default);
    Task ArsivleAsync(int id, bool arsiv, CancellationToken ct = default);
    /// <summary>Proje formundaki açılır listeler: aktif kullanıcılar ve portföyler.</summary>
    Task<ProjeSecenekleri> SecenekleriGetirAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ProjeUyeDto>> UyeleriGetirAsync(int projeId, CancellationToken ct = default);
}

public interface IGorevServisi
{
    Task<IReadOnlyList<GorevOzetDto>> ProjeGorevleriAsync(int projeId, CancellationToken ct = default);
    Task<IReadOnlyList<GorevOzetDto>> BanaAtananlarAsync(bool sadeceAcik = true, CancellationToken ct = default);
    Task<GorevOzetDto?> GetirAsync(int id, CancellationToken ct = default);
    Task<int> KaydetAsync(GorevKaydetDto dto, CancellationToken ct = default);
    Task SilAsync(int id, CancellationToken ct = default);
}

public interface IAyarServisi
{
    /// <summary>Oturumdaki kullanıcının kayıtlı tema anahtarı; hiç seçmediyse null.</summary>
    Task<string?> TemaGetirAsync(CancellationToken ct = default);
    Task TemaKaydetAsync(string tema, CancellationToken ct = default);
}

public interface IPanelServisi
{
    /// <summary>Oturumdaki kullanıcının ana paneli. Yöneticiler her şeyi, diğerleri yalnızca kendi proje ve ekiplerini görür.</summary>
    Task<PanelDto> GetirAsync(CancellationToken ct = default);
}

public interface IOrnekVeriServisi
{
    /// <summary>Boş bir veritabanında paneli denemek için örnek ekip, proje ve görev ekler. Zaten eklenmişse hiçbir şey yapmaz.</summary>
    Task<bool> EkleAsync(CancellationToken ct = default);
}

public interface IVeritabaniHazirlayici
{
    /// <summary>Migration'ları uygular ve ilk verileri (roller, yetkiler, yönetici) ekler.</summary>
    Task HazirlaAsync(CancellationToken ct = default);
}
