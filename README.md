<p align="center">
  <img src="src/Dumen.WinForms/Kaynaklar/logo.png" alt="Dümen logosu" width="110">
</p>

<h1 align="center">Dümen</h1>

<p align="center">
  Küçük ekipler ve öğrenci grupları için, yapay zeka destekli proje yönetim otomasyonu.
</p>

<p align="center">
  <img src="https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white" alt=".NET 10">
  <img src="https://img.shields.io/badge/WinForms-DevExpress%2026.1-FF7200" alt="DevExpress WinForms 26.1">
  <img src="https://img.shields.io/badge/PostgreSQL-Supabase-3FCF8E?logo=supabase&logoColor=white" alt="Supabase PostgreSQL">
  <img src="https://img.shields.io/badge/Yapay%20zeka-Gemini%20%7C%20Ollama-8E75B2" alt="Gemini ve Ollama">
  <img src="https://img.shields.io/badge/Test-xUnit-5E7354" alt="xUnit">
</p>

![Pano ekranı](docs/gorseller/pano.png)

## İçindekiler

- [Proje hakkında](#proje-hakkında)
- [Özellikler](#özellikler)
- [Kullanılan teknolojiler](#kullanılan-teknolojiler)
- [Mimari](#mimari)
- [Kurulum ve çalıştırma](#kurulum-ve-çalıştırma)
- [Testler](#testler)
- [Güvenlik](#güvenlik)

## Proje hakkında

Dümen, bir ekibin projelerini, görevlerini ve teslim tarihlerini tek yerden yönetmesini sağlayan bir Windows masaüstü uygulamasıdır. Ekip üyeleri kendi bilgisayarlarından aynı verilerle çalışır; herkes yalnızca kendi ekibinin projelerini ve rolünün izin verdiği işlemleri görür.

Uygulamadaki asistana günlük dille soru sorulabilir ya da iş yaptırılabilir. Asistan, veride bir değişiklik yapmadan önce her zaman onay ister.

> Bu sayfadaki bütün kişi, ekip ve proje adları örnek veridir.

## Özellikler

### Kanban panosu

Görevler sütunlar arasında sürüklenerek taşınır. Her değişiklikten sonra çıkan bildirimdeki **Geri al** ile işlem geri alınabilir.

![Bir görevin sürüklenerek başka sütuna taşınması](docs/gorseller/kanban-surukle.gif)

### Yapay zeka asistanı

"Yarına şu görevi ekle, bana ata" gibi bir istek yeterlidir. Asistan projeyi, kişiyi ve tarihi bulur, ne yapacağını gösterir ve onaydan sonra uygular. Kullanıcının yetkisi olmayan bir işlemi asistan da yapamaz.

![Asistanla görev ekleme](docs/gorseller/asistan.gif)

### Zaman çizelgesi

Görevler Gantt görünümünde gün, hafta ya da ay ölçeğinde izlenir. Tarihler çubuklar sürüklenerek değiştirilir, kilometre taşları eklenir.

![Zaman çizelgesi](docs/gorseller/zaman-cizelgesi.png)

### Görev ayrıntıları

Her görevde açıklama, alt görevler, etiketler, öncelik, tarihler, yorumlar ve dosya ekleri bulunur. Eklenen resimler yüklenmeden önce küçültülüp WebP biçimine çevrilir.

<p align="center">
  <img src="docs/gorseller/gorev-detayi.png" alt="Görev ayrıntıları penceresi" width="760">
</p>

### Diğer ekranlar

| Takvim | Raporlar |
| :---: | :---: |
| ![Takvim](docs/gorseller/takvim.png) | ![Raporlar](docs/gorseller/raporlar.png) |
| Görevlerin son tarihleri, kilometre taşları ve proje bitişleri | Proje ilerlemesi, görev durumları, iş yükü ve gecikmeler |

| Projeler | Ekip |
| :---: | :---: |
| ![Projeler](docs/gorseller/projeler.png) | ![Ekip](docs/gorseller/ekip.png) |
| Proje kartları, durum filtreleri, arşivleme ve silme | Üyeler, katılma istekleri, alt ekipler ve roller |

### Öne çıkan diğer özellikler

- **Ekip ve roller:** Ekibe davet koduyla katılma isteği gönderilir, yetkili kişi onaylar. Yönetici, Ekip Lideri ve Üye rolleri hazır gelir; yeni roller oluşturulup yetkileri seçilebilir.
- **Günlük özet:** Pano, açık ve geciken işleri kısa bir metinle özetler. Yapay zeka kullanılamıyorsa özet kurallarla oluşturulur.
- **Şifre sıfırlama:** Hesabın e-postasına gönderilen 6 haneli kodla yeni şifre belirlenir.
- **Temalar:** Krem (varsayılan), açık ve koyu.
- **Kısayollar:** `Ctrl+K` arama, `Ctrl+N` yeni görev, `Ctrl+J` asistan, `F5` yenileme.

## Kullanılan teknolojiler

| Alan | Teknoloji | Ne için kullanılıyor? |
| --- | --- | --- |
| Dil ve platform | C#, .NET 10 | Bütün projeler |
| Masaüstü arayüzü | Windows Forms, DevExpress WinForms 26.1 | Ekranlar, tema ve form bileşenleri |
| Sohbet arayüzü | DevExpress AI Chat Control | Asistan paneli |
| Sunucu | ASP.NET Core | Masaüstünün bağlandığı API |
| Veri erişimi | Entity Framework Core 10, Npgsql | Sorgular ve veritabanı güncellemeleri (migration) |
| Veritabanı | PostgreSQL (Supabase) | Ortak veriler |
| Dosya depolama | Supabase Storage | Görev ekleri |
| Yapay zeka | Microsoft.Extensions.AI | Sağlayıcıdan bağımsız asistan ve araç çağırma |
| Yapay zeka sağlayıcıları | Google Gemini (varsayılan), Ollama | Bulutta ya da bilgisayarda çalışan modeller |
| Resim işleme | SkiaSharp | Küçültme ve WebP'ye çevirme |
| E-posta | Brevo API | Şifre sıfırlama kodları |
| Şifreleme | ASP.NET Core Identity, Windows DPAPI | Şifre özetleri ve yerel anahtar koruması |
| Günlük kaydı | Serilog | Masaüstü uygulamasının hata kayıtları |
| Test | xUnit, Shouldly, ASP.NET Core Mvc.Testing | Birim ve sunucu testleri |
| Yayın | Docker, Render | Sunucunun paketlenmesi ve barındırılması |

## Mimari

Masaüstü uygulaması veritabanına doğrudan bağlanmaz. Bütün işlemler sunucudan geçer ve yetkiler sunucuda denetlenir.

```mermaid
flowchart LR
    UI["Dumen.WinForms<br/>Masaüstü arayüzü"] --> IST["Dumen.Istemci<br/>Sunucu bağlantısı"]
    UI --> AI["Dumen.AI<br/>Asistan"]
    AI --> LLM["Gemini / Ollama"]
    IST -->|HTTPS| API["Dumen.Api<br/>Sunucu"]
    API --> INF["Dumen.Infrastructure<br/>İş kuralları ve veri erişimi"]
    INF --> DB[("PostgreSQL")]
    INF --> MAIL["Brevo"]
    INF -->|süreli adres| ST[("Supabase Storage")]
    IST -->|dosya aktarımı| ST
```

| Proje | Sorumluluğu |
| --- | --- |
| `Dumen.Domain` | Varlıklar, sabitler ve yetki tanımları |
| `Dumen.Application` | Servis arayüzleri, veri modelleri ve istemci ile sunucunun ortak sözleşmesi |
| `Dumen.Infrastructure` | İş kuralları, veritabanı, dosya deposu ve e-posta |
| `Dumen.Api` | Sunucu, oturum denetimi ve istek sınırları |
| `Dumen.Istemci` | Masaüstünün sunucuyla haberleşmesi |
| `Dumen.AI` | Asistan, araçları ve sağlayıcı seçimi |
| `Dumen.WinForms` | Masaüstü arayüzü |
| `Dumen.Tests` | Otomatik testler |

## Kurulum ve çalıştırma

### Gereksinimler

- Windows 10 ya da 11
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- .NET 10 destekli Visual Studio 2026 (önerilir) ya da komut satırı
- NuGet kaynağı tanımlı DevExpress WinForms 26.1.7 bileşenleri
- Asistan için bir Gemini API anahtarı ya da [Ollama](https://ollama.com)

### 1. Projeyi indir

```powershell
git clone https://github.com/merenyprkc/Dumen.git
cd Dumen
```

### 2. Uygulamayı çalıştır

```powershell
dotnet run --project src/Dumen.WinForms
```

Visual Studio kullanılıyorsa `Dumen.slnx` açılır, başlangıç projesi olarak `Dumen.WinForms` seçilir ve `F5` ile çalıştırılır.

Uygulama varsayılan olarak yayındaki sunucuya bağlanır; veritabanı kurmak gerekmez. Sunucu bir süre kullanılmadıysa ilk açılış bir dakika kadar sürebilir.

### 3. İlk kullanım

1. Giriş ekranındaki **Kaydol** ile hesap aç.
2. Yeni bir ekip kur ya da davet koduyla bir ekibe katılma isteği gönder.
3. Uygulamayı hızlıca denemek için yeni ekibin boş Pano ekranındaki **Örnek veri ekle** düğmesini kullan.

<p align="center">
  <img src="docs/gorseller/giris.png" alt="Giriş ekranı" width="380">
</p>

### 4. Asistanı ayarla

**Ayarlar** ekranında sağlayıcı seçilir:

- **Gemini:** [Google AI Studio](https://aistudio.google.com/apikey) üzerinden alınan anahtar girilir.
- **Ollama:** Bilgisayarda çalışır. Araç çağırmayı destekleyen bir model indirilir:

```powershell
ollama pull qwen2.5-coder:7b
```

Asistan ayarlanmadan da diğer bütün özellikler kullanılabilir.

<details>
<summary><b>Sunucuyu yerelde çalıştırma (isteğe bağlı)</b></summary>

<br>

Boş bir PostgreSQL veritabanı gerekir. Tablolar sunucu ilk açıldığında kendiliğinden oluşturulur. `SIFRE` yerine kendi belirlediğin şifreyi yaz.

```powershell
docker run --name dumen-db -e POSTGRES_PASSWORD=SIFRE -e POSTGRES_DB=dumen -p 5432:5432 -d postgres:17-alpine
```

```powershell
$env:ConnectionStrings__Dumen = "Host=localhost;Database=dumen;Username=postgres;Password=SIFRE"
dotnet run --project src/Dumen.Api --no-launch-profile --urls http://localhost:5000
```

Ardından ikinci bir terminalde masaüstü uygulaması bu sunucuya yönlendirilir:

```powershell
$env:Sunucu__Adres = "http://localhost:5000"
dotnet run --project src/Dumen.WinForms
```

Sunucunun ortam değişkenleri:

| Değişken | Zorunlu mu? | Açıklama |
| --- | :---: | --- |
| `ConnectionStrings__Dumen` | Evet | PostgreSQL bağlantı bilgisi |
| `Supabase__Anahtar` | Hayır | Dosya ekleri için depo anahtarı |
| `Supabase__Adres` | Hayır | Supabase proje adresi; Supabase bağlantı bilgisinden bulunabiliyorsa gerekmez |
| `Eposta__Anahtar` | Hayır | Şifre sıfırlama e-postaları için Brevo anahtarı |
| `Eposta__Gonderen` | Hayır | Gönderen e-posta adresi |

İsteğe bağlı bir değer verilmezse yalnızca ilgili özellik kapalı kalır.

</details>

## Testler

```powershell
dotnet test src/Dumen.Tests
```

Testler bellek içi veritabanıyla çalışır; ayrı bir veritabanı kurmak gerekmez. Yetkiler, oturumlar, ekip akışı, görevler, raporlar, dosya ekleri, şifre sıfırlama ve asistan davranışı test edilir.

## Güvenlik

- Veritabanı bilgileri ve servis anahtarları yalnızca sunucunun ortam değişkenlerinde tutulur; masaüstü uygulamasında ve depoda bulunmaz.
- Şifreler ve oturum anahtarları veritabanına açık halde değil, özetlenerek kaydedilir.
- Hatalı giriş denemelerinde hesap geçici olarak kilitlenir; giriş ve kod isteme sayısı sınırlıdır.
- Sunucu bağlantısında HTTPS zorunludur; yalnızca aynı bilgisayardaki sunucuya şifresiz bağlanılabilir.
- Dosyalar gizli bir depoda durur ve kısa süre geçerli adreslerle açılır. Program ve betik dosyaları eklenemez.
- Gemini anahtarı kullanıcının bilgisayarında, Windows hesabına bağlı olarak şifrelenir.
