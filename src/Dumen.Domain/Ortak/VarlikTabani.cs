namespace Dumen.Domain.Ortak;

/// <summary>
/// Tüm tabloların ortak alanları: kimlik, denetim bilgisi, yumuşak silme ve eş zamanlılık.
/// </summary>
public abstract class VarlikTabani
{
    public int Id { get; set; }

    public DateTime OlusturmaTarihi { get; set; }
    public int? OlusturanId { get; set; }
    public DateTime? GuncellemeTarihi { get; set; }
    public int? GuncelleyenId { get; set; }

    /// <summary>Yumuşak silme. Silinen kayıtlar sorgulara gelmez.</summary>
    public bool SilindiMi { get; set; }

    /// <summary>İyimser eş zamanlılık kontrolü için SQL Server rowversion.</summary>
    public byte[] RowVersion { get; set; } = [];
}
