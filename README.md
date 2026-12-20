# MarkItDown Desktop

[Microsoft MarkItDown](https://github.com/microsoft/markitdown) için sürükle-bırak destekli Windows masaüstü arayüzü.

PDF, Word, PowerPoint, Excel ve daha birçok belgeyi tek tıkla **Markdown**'a çevirir. Böylece belgeleri Claude, ChatGPT gibi dil modellerine çok daha az token harcayarak yükleyebilirsiniz.

![MarkItDown Desktop ekran görüntüsü](docs/ekran-goruntusu.png)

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

## Gereksinimler

- Windows 10 / 11
- [.NET 9 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/9.0)
- Python 3.10+ ve MarkItDown:

```bash
pip install "markitdown[all]"
```

## Kullanım

1. Uygulamayı açın. Sağ üstteki rozet **"MarkItDown hazır"** göstermelidir.
2. Dosyaları kesikli çizgili alana sürükleyip bırakın ya da **Ekle** ile seçin.
3. **Dönüştür**'e basın.
4. Hazır olan dosyayı **Önizle**, **Kopyala** ya da **Kaydet…** ile kullanın.

Dönüştürme sonucu diske otomatik yazılmaz; yalnızca siz kaydettiğinizde, seçtiğiniz konuma kaydedilir.

## Derleme

```bash
git clone https://github.com/senanurates/MarkItDownDesktop.git
cd MarkItDownDesktop
dotnet run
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
