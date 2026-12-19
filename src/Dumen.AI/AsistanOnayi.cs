namespace Dumen.AI;

/// <summary>Asistanın yapmak istediği bir değişiklik; onay penceresinde bir satır olarak görünür.</summary>
public sealed record OneriSatiri(string Baslik, string? Ayrinti = null, IReadOnlyList<string>? AltMaddeler = null);

/// <summary>Kullanıcıya sorulacak değişiklikler. Secilebilir ise kullanıcı istemediği satırların işaretini kaldırabilir.</summary>
public sealed record AsistanOnerisi(string Baslik, IReadOnlyList<OneriSatiri> Satirlar, string DugmeMetni, bool Secilebilir);

/// <summary>
/// Asistanın veri değiştiren araçları bu arayüzle onay ister. Onay, modelin sözüne bırakılmaz:
/// kullanıcı pencerede kabul etmeden hiçbir araç kayıt yapamaz.
/// </summary>
public interface IAsistanOnayi
{
    /// <summary>Kabul edilen satırların sıra numaraları; kullanıcı vazgeçtiyse boş liste.</summary>
    Task<IReadOnlyList<int>> SorAsync(AsistanOnerisi oneri, CancellationToken ct = default);
    /// <summary>Değişiklik kaydedildi: açık ekran yenilenir ve kısa bir bildirim çıkar.</summary>
    void Uygulandi(string metin, Func<Task>? geriAl = null);
}
