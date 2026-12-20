# MarkItDown Desktop

[Microsoft MarkItDown](https://github.com/microsoft/markitdown) için sürükle-bırak destekli Windows masaüstü arayüzü.

PDF, Word, PowerPoint, Excel ve daha birçok belgeyi tek tıkla **Markdown**'a çevirir. Böylece belgeleri Claude, ChatGPT gibi dil modellerine çok daha az token harcayarak yükleyebilirsiniz.

[![Son sürüm](https://img.shields.io/github/v/release/senanurates/MarkItDownDesktop?label=s%C3%BCr%C3%BCm&color=6d4dec)](https://github.com/senanurates/MarkItDownDesktop/releases/latest)
[![Lisans](https://img.shields.io/github/license/senanurates/MarkItDownDesktop?label=lisans&color=6d4dec)](LICENSE)
![Platform](https://img.shields.io/badge/platform-Windows-6d4dec)

![MarkItDown Desktop ekran görüntüsü](docs/ekran-goruntusu.png)

## ⬇️ İndir

**[Son sürümü indir (MarkItDownDesktop.exe)](https://github.com/senanurates/MarkItDownDesktop/releases/latest)**

Tek dosyadır, kurulum gerektirmez ve .NET içinde gömülü gelir. İndirip çift tıklamanız yeterli.

> Uygulama dijital olarak imzalı olmadığı için Windows ilk açılışta *"Windows bilgisayarınızı korudu"* uyarısı gösterebilir. **Ek bilgi → Yine de çalıştır** ile açabilirsiniz.

## Gereksinimler

- Windows 10 / 11
- Python 3.10+ ve MarkItDown:

```bash
pip install "markitdown[all]"
```

Uygulama açıldığında sağ üstteki rozet **"MarkItDown hazır"** gösteriyorsa her şey yolundadır.

## Özellikler

- 🖱️ Dosya ya da klasörleri sürükleyip bırakarak toplu dönüştürme
- 📄 PDF, DOCX, PPTX, XLSX, XLS, HTML, CSV, JSON, XML, EPUB, TXT ve ZIP desteği
- 👁️ Markdown çıktısını önizleme, karakter ve yaklaşık token sayısını görme
- 📋 Tek tıkla panoya kopyalama (doğrudan bir LLM'e yapıştırmak için)
- 💾 İsteğe bağlı kaydetme: konumu her seferinde siz seçersiniz ya da varsayılan bir klasör belirlersiniz
- 🕘 Kaydedilen dosyaların geçmişi
- ⚙️ Ayarlar: varsayılan klasör, kaydettikten sonra klasörü açma, geçmişi tutma
- ⚠️ Taranmış (metin içermeyen) PDF'leri algılayıp uyarma
- ⌨️ Kısayollar: `Ctrl+O` dosya ekle, `Ctrl+S` kaydet, `Ctrl+C` kopyala, `Enter` önizle, `Delete` listeden kaldır

## Kullanım

1. Uygulamayı açın.
2. Dosyaları kesikli çizgili alana sürükleyip bırakın ya da **Ekle** ile seçin.
3. **Dönüştür**'e basın.
4. Hazır olan dosyayı **Önizle**, **Kopyala** ya da **Kaydet…** ile kullanın.

Dönüştürme sonucu diske otomatik yazılmaz; yalnızca siz kaydettiğinizde, seçtiğiniz konuma kaydedilir.

## Kaynak koddan derleme

Kaynak koddan derlemek için ek olarak [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) gerekir.

```bash
git clone https://github.com/senanurates/MarkItDownDesktop.git
cd MarkItDownDesktop
dotnet run
```

Tek dosyalık `.exe` üretmek için:

```bash
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o bin\Yayin
```

## Proje yapısı

| Dosya | Açıklama |
|---|---|
| `AnaForm.cs` | Ana pencere, sol menü ve sayfalar (Ana Sayfa, Geçmiş, Hakkında, Ayarlar) |
| `Kontroller.cs` | Özel çizilen kontroller: buton, menü butonu, kart, anahtar, liste |
| `Tema.cs` | Renkler, simgeler, ölçekleme ve çizim yardımcıları |
| `Modeller.cs` | Dosya kaydı, geçmiş ve JSON tabanlı ayarlar |
| `OnizlemeForm.cs` | Markdown önizleme penceresi |

## Nasıl çalışır?

Uygulama, her dosya için arka planda şu komutu çalıştırır ve çıktıyı bellekte tutar:

```bash
python -m markitdown "dosya.pdf"
```

Python sırasıyla `python`, `py -3` ve `python3` komutlarıyla aranır. Ayarlar ve geçmiş `%AppData%\MarkItDownDesktop\ayarlar.json` dosyasında saklanır.

## Sınırlamalar

- Taranmış/görüntü tabanlı PDF'lerden metin çıkarılamaz (OCR gerekir).
- Grafikler, şekiller ve karmaşık formüller Markdown'a aktarılmaz.

## Lisans

[MIT](LICENSE)
