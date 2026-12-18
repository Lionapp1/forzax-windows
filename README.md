<p align="center">
  <img src="assets/forzaX-512.png" width="128" alt="forzaX ikonu" />
</p>

<h1 align="center">forzaX</h1>

<p align="center">
  Galatasaray haberleri, fikstürü ve puan durumu için modern bir Windows uygulaması.<br/>
  WinUI 3 · Windows App SDK · .NET 8
</p>

---

## Nedir?

forzaX; Galatasaray'ın son haberlerini tek akışta toplayan, sıradaki maçı geri sayımla
gösteren ve Süper Lig puan durumunu takip eden açık kaynaklı bir masaüstü uygulamasıdır.
Resmî bir uygulama değildir; taraftar için geliştirilmiştir.

## Özellikler

- **Gerçek haber akışı:** Galatasaray.org, Google Haberler, Hürriyet, Sabah ve Habertürk RSS
  kaynaklarından birleştirilir; Galatasaray dışı içerik süzülür, tekrarlar temizlenir.
- **Okuma odaklı arayüz:** öne çıkan haber kartı, kaynak etiketi, kısa özet, göreli zaman,
  arama ve "Tümü / Kulüp / Basın" filtresi.
- **Uygulama içi tam okuma:** haber sayfası indirilir, menü/reklam gürültüsü temizlenir ve
  yazı boyutu, satır aralığı ve başlık hiyerarşisiyle okunabilir bir metin olarak gösterilir;
  içerik alınamazsa özet + tarayıcı seçeneği sunulur.
- **Fikstür:** sıradaki maç kartı (takım armaları, stat, lig), canlı geri sayım ve sezon
  sonuçları; son 5 maçın form özeti.
- **Puan Durumu:** ESPN'den Süper Lig puan durumu; Galatasaray satırı vurgulanır.
- **Kulüp:** Galatasaray hakkında kısa bilgiler ve öne çıkan başarılar.
- **Otomatik yenileme:** haberler varsayılan olarak 2 dakikada bir, fikstür 5 dakikada bir
  kendini günceller (ayarlardan değiştirilebilir).
- **Çevrimdışı önbellek:** internet yokken son haber, fikstür ve puan durumu açılır.
- **Uygulama içi güncelleme:** GitHub sürümlerini kontrol eder, yeni sürümü indirir,
  uygulamayı yeniden başlatarak kurar.
- **Modern açık tema:** sarı-kırmızı marka renkleri, yuvarlatılmış kartlar ve akıcı geçişler.

## İndirme

[Releases](https://github.com/Lionapp1/forzax-windows/releases) sayfasından
`forzaX-win-x64.zip` dosyasını indir:

1. ZIP'i kalıcı bir klasöre çıkart (ör. `C:\Programlar\forzaX`).
2. `ForzaX.exe` dosyasına çift tıkla.

> Uygulama imzasız bir EXE içerir; Windows SmartScreen "Bilinmeyen yayıncı" uyarısı
> gösterebilir. "Daha fazla bilgi" → "Yine de çalıştır" ile açabilirsin. Tüm dosyaları
> aynı klasörde tut; güncelleme bu klasöre yazılır.

## Geliştirme

Gereksinimler: .NET 8 SDK, Windows 10/11, Visual Studio 2022 (WinUI iş yükü) önerilir.

```powershell
# çekirdek testleri
dotnet run --project tests/ForzaX.Core.Tests/ForzaX.Core.Tests.csproj

# uygulamayı derle (x64)
dotnet build src/ForzaX.App/ForzaX.App.csproj -c Debug -p:Platform=x64

# yayınlanabilir paket
dotnet publish src/ForzaX.App/ForzaX.App.csproj -c Release -r win-x64 --self-contained true `
  -p:Platform=x64 -p:WindowsAppSDKSelfContained=true -p:WindowsPackageType=None -o publish
```

## Sürüm çıkarma

`main` dalına sürümü artıran bir değişiklik gönderdikten sonra:

```powershell
git tag v1.0.0
git push origin v1.0.0
```

GitHub Actions (`build` iş akışı) testleri çalıştırır, `win-x64` EXE paketini üretir ve
tag için otomatik olarak bir GitHub Release oluşturur. Uygulamanın güncelleme kontrolü
bu sürümleri okur.

## Proje yapısı

| Yol | Açıklama |
| --- | --- |
| `src/ForzaX.Core/` | Platformdan bağımsız çekirdek: modeller, RSS ayrıştırıcı, haber/fikstür/puan durumu servisleri, ayarlar ve güncelleme servisi |
| `src/ForzaX.App/` | WinUI 3 arayüzü: pencereler, sayfalar, görünüm modelleri, dönüştürücüler, görseller |
| `tests/ForzaX.Core.Tests/` | xUnit testleri (RSS, önbellek, birleştirme, güncelleme paketi) |
| `assets/` | İkon kaynağı ve üretim betiği |
| `.github/workflows/build.yml` | Windows derlemesi, testler ve sürüm yayınlama |

## Veri kaynakları

Haberler: Galatasaray.org RSS · Google Haberler · Hürriyet · Sabah · Habertürk  
Fikstür ve sonuçlar: ESPN (Süper Lig) · TheSportsDB  
Puan durumu: ESPN

forzaX, Galatasaray Spor Kulübü ile bağlantılı değildir. Tüm marka ve içerik hakları
ilgili sahiplerine aittir.

## Lisans

[MIT](LICENSE) © 2026 Lionapp1
