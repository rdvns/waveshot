# WaveShot

Windows 11 için son derece hafif, sıfır harici NuGet bağımlılıklı, saf **C# / .NET 8 WPF + Win32 P/Invoke** ile geliştirilmiş modern ekran görüntüsü uygulaması. CleanShot X ve Raycast estetiğinden ilham alan minimalist arayüze sahiptir.

## Özellikler

- **Ultra Hafif & Native:** Electron veya WebView2 kullanmaz; doğrudan .NET 8 WPF ve Win32 API çağrılarıyla (WinForms bağımlılığı bile olmadan) çalışır.
- **PerMonitorV2 & Çoklu Monitör Desteği:** `app.manifest` içinde `PerMonitorV2` DPI awareness tanımlıdır. Yakalama ve koordinat hesaplamaları `VirtualScreen` sınırları üzerinden tüm monitörlerde fiziksel piksel doğruluğuyla yapılır.
- **Temiz Bellek Yönetimi:** Ekran yakalama sonrası tüm GDI nesneleri (`HDC`, `HBITMAP`) `finally` bloğunda anında serbest bırakılır. Kırpılan görsel ana ekran tamponundan bağımsız kopyalanır (`CropDetached`).
- **Sistem Tepsisi & Global Kısayol:** Arka planda sessizce sistem tepsisinde çalışır. Tek örnek (single-instance) korumasına sahiptir. `RegisterHotKey` ile global kısayol tanımlar (varsayılan: `Ctrl + Shift + S`).
  - Tepsi ikonuna sol tıklama: Alan yakalamayı başlatır.
  - Tepsi ikonuna sağ tıklama: *Alan Yakala, Tam Ekran Yakala, Ayarlar, Çıkış*.
- **Akıllı Alan Seçimi (Region Capture Overlay):**
  - Tüm ekranların anlık görüntüsünü dondurur ve çerçevesiz, en üstte (`Topmost`) bir seçim katmanı açar.
  - Seçim dışındaki alanları hafifçe karartır (`#70000000`); seçili alan tam parlak görünür.
  - Seçim köşesinde canlı piksel boyutunu gösteren rozet (`1280 × 720`) yer alır.
  - Seçim bırakıldığında ekran dışına taşmayacak şekilde hap şeklinde (pill) yüzer araç çubuğu açılır: **Kopyala**, **Kaydet**, **Sabitle**, **Düzenle**, **İptal**.
- **Ekrana Sabitle (Pin Window):** Seçilen görüntüyü çerçevesiz, her zaman üstte (`Topmost`), sürüklenebilir bir pencere olarak ekrana sabitler. Fare tekerleğiyle `%25` – `%400` arası yakınlaştırılabilir, sağ tık menüsüyle kopyalanabilir, kaydedilebilir veya opaklığı (`%100` / `%80` / `%50`) ayarlanabilir.
- **Hafif Düzenleyici & Beautify Modu:**
  - Çizim araçları: **Ok**, **Dikdörtgen**, **Fosforlu Kalem**, **Sansürleme (Pixelate)**, **Metin**, **Geri Al (`Ctrl + Z`)**.
  - 5 hızlı renk seçeneği.
  - **Beautify Paneli:** 8 hazır gradyan arka plan (*Aurora, Okyanus, Gün Batımı, Gece, Zümrüt, Kehribar, Grafit, Açık*), iç boşluk (`0–96 px`), köşe yuvarlatma (`0–32 px`) ve yumuşak gölge ayarı.
  - Sağ üstten tek tıkla **Kopyala** ve **Kaydet**.
- **OLED Koyu & Açık Tema:** Varsayılan olarak ultra koyu OLED tema (`#0D0D0F` / `#161618`) kullanır; Ayarlar penceresinden tek anahtarla temiz Açık (Light) moda geçilebilir.
- **Şık Toast Bildirimleri:** Sağ altta kendiliğinden kaybolan bildirimler gösterir. Kayıt bildirimine tıklandığında ilgili PNG dosyasını Dosya Gezgini'nde seçili olarak açar.

## Klavye Kısayolları

| Bağlam | Kısayol | İşlev |
| --- | --- | --- |
| Global | `Ctrl + Shift + S` | Alan yakalamayı başlat (Ayarlar'dan değiştirilebilir) |
| Alan Seçimi | `ESC` / Sağ Tık | Yakalamayı iptal et |
| Alan Seçimi | `Enter` / `Ctrl + C` | Seçili alanı panoya kopyala |
| Alan Seçimi | `Ctrl + S` | Seçili alanı PNG olarak kaydet |
| Sabitlenmiş Pencere | `Fare Tekerleği` | Yakınlaştır / uzaklaştır (`%25–%400`) |
| Sabitlenmiş Pencere | `Ctrl + C` / `Ctrl + S` | Kopyala / kaydet |
| Sabitlenmiş Pencere | `Çift Tık` / `ESC` | Pencereyi kapat |
| Düzenleyici | `Ctrl + Z` | Son çizimi geri al |
| Düzenleyici | `Ctrl + C` / `Ctrl + S` | Kopyala / kaydet |
| Düzenleyici | `ESC` | Düzenleyiciyi kapat (metin girişi açıksa girişi iptal eder) |
| Düzenleyici (Metin) | `Enter` | Metni ekle |

## Proje Yapısı

```text
WaveShot/
├── App.xaml / App.xaml.cs          # Uygulama yaşam döngüsü, tepsi menüsü ve yakalama akışı
├── app.manifest                    # PerMonitorV2 DPI awareness ve Windows 10/11 uyumluluk
├── WaveShot.csproj                 # .NET 8 WPF proje dosyası (harici NuGet yok)
├── Controls/
│   └── AnnotationCanvas.cs         # Ok, dikdörtgen, fosforlu kalem, pixelate ve metin tuvali
├── Helpers/
│   ├── NativeMethods.cs            # Win32 API P/Invoke tanımları (GDI, DWM, HotKey, Tray)
│   ├── DpiHelper.cs                # VirtualScreen, monitör çalışma alanı ve DWM stilleri
│   ├── ScreenCaptureHelper.cs      # GDI BitBlt yakalama ve bağımsız kırpma (CropDetached)
│   ├── HotKeyHelper.cs             # Global kısayol kaydı (RegisterHotKey)
│   └── TrayIconHelper.cs           # Saf Win32 sistem tepsisi ikonu (Shell_NotifyIconW)
├── Models/
│   ├── AppSettings.cs              # Kullanıcı ayarları modeli
│   ├── AnnotationItem.cs           # Çizim öğesi modeli ve araç enum'u
│   └── BeautifyOptions.cs          # Gradyan ön ayarları ve Beautify seçenekleri
├── Services/
│   ├── SettingsService.cs          # JSON ayar okuma/yazma
│   ├── ThemeService.cs             # Dinamik Koyu / Açık tema değişimi
│   ├── ImageExportService.cs       # Panoya kopyalama ve otomatik PNG kayıt
│   └── NotificationService.cs      # Toast bildirim yöneticisi
├── Themes/
│   ├── DarkTheme.xaml              # OLED koyu renk paleti
│   ├── LightTheme.xaml             # Açık renk paleti
│   └── Controls.xaml               # Pill buton, slider, toggle switch ve menü stilleri
└── Views/
    ├── RegionCaptureWindow.*       # Çoklu monitör seçim katmanı ve yüzer araç çubuğu
    ├── PinWindow.*                 # Her zaman üstte sabitleme penceresi
    ├── EditorWindow.*              # Düzenleyici ve Beautify paneli
    ├── SettingsWindow.*            # Ayarlar penceresi
    └── ToastWindow.*               # Kendiliğinden kaybolan bildirim penceresi
```

## Gereksinimler

- Windows 10 / Windows 11
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

## Derleme ve Çalıştırma

Proje klasöründe aşağıdaki komutları çalıştırın:

```powershell
# Release modunda derle
dotnet build -c Release

# Uygulamayı çalıştır (sistem tepsisinde arka planda başlar)
dotnet run -c Release
```

Derlenen çalıştırılabilir dosya şu konumda oluşturulur:

```text
bin\Release\net8.0-windows\WaveShot.exe
```

> **Not:** `dotnet` komutu sistem `PATH`'inde tanımlı değilse `& "$env:USERPROFILE\.dotnet\dotnet.exe"` şeklinde tam yoluyla çalıştırabilirsiniz.

## Ayarlar ve Kayıt Konumları

- **Ayar dosyası:** `%APPDATA%\WaveShot\settings.json`
- **Varsayılan kayıt klasörü:** `Resimler\Screenshots` (Ayarlar'dan değiştirilebilir)
- **Dosya adı biçimi:** `WaveShot_yyyy-MM-dd_HH-mm-ss.png`

## Lisans

Bu proje kişisel / açık kaynak kullanım için hazırlanmıştır; dilediğiniz gibi geliştirebilirsiniz.
