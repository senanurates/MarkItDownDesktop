using System.Text.Json;

namespace MarkItDownDesktop;

internal enum Durum { Bekliyor, Donusturuluyor, Tamam, Uyari, Hata }

/// <summary>Listedeki bir dosya ve dönüştürme sonucu.</summary>
internal sealed class DosyaKaydi
{
    public DosyaKaydi(string kaynak, long boyut)
    {
        Kaynak = kaynak;
        Boyut = boyut;
    }

    public string Kaynak { get; }
    public long Boyut { get; }
    public Durum Durum { get; set; } = Durum.Bekliyor;
    public string? Detay { get; set; }
    public string? Markdown { get; set; }
    public string? KaydedilenYol { get; set; }

    public int KarakterSayisi => Markdown?.Length ?? 0;

    /// <summary>Kaba token tahmini (yaklaşık 4 karakter = 1 token).</summary>
    public int TahminiToken => (int)Math.Ceiling(KarakterSayisi / 4.0);

    public string MdAdi => Path.GetFileNameWithoutExtension(Kaynak) + ".md";
}

/// <summary>Geçmiş sayfasında gösterilen bir kayıt.</summary>
internal sealed class GecmisKaydi
{
    public string Ad { get; set; } = "";
    public string Kaynak { get; set; } = "";
    public string Yol { get; set; } = "";
    public DateTime Tarih { get; set; }
    public int Karakter { get; set; }
}

/// <summary>%AppData%\MarkItDownDesktop\ayarlar.json içinde saklanan ayarlar ve geçmiş.</summary>
internal sealed class UygulamaAyarlari
{
    private const int GecmisSiniri = 200;
    private static readonly JsonSerializerOptions JsonAyari = new() { WriteIndented = true };

    public string? VarsayilanKlasor { get; set; }
    public string? SonKlasor { get; set; }
    public bool HerSeferindeSor { get; set; } = true;
    public bool KaydedinceKlasoruAc { get; set; }
    public bool GecmisiTut { get; set; } = true;
    public List<GecmisKaydi> Gecmis { get; set; } = new();

    private static string AyarKlasoru =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MarkItDownDesktop");

    private static string AyarDosyasi => Path.Combine(AyarKlasoru, "ayarlar.json");

    public static UygulamaAyarlari Yukle()
    {
        try
        {
            if (File.Exists(AyarDosyasi))
                return JsonSerializer.Deserialize<UygulamaAyarlari>(File.ReadAllText(AyarDosyasi)) ?? new();
        }
        catch
        {
            // Bozuk ayar dosyası: varsayılanlarla devam et
        }

        return new();
    }

    public void Kaydet()
    {
        try
        {
            Directory.CreateDirectory(AyarKlasoru);
            File.WriteAllText(AyarDosyasi, JsonSerializer.Serialize(this, JsonAyari));
        }
        catch
        {
            // Ayarlar kaydedilemezse uygulama çalışmaya devam eder
        }
    }

    public void GecmiseEkle(GecmisKaydi kayit)
    {
        Gecmis.Insert(0, kayit);
        if (Gecmis.Count > GecmisSiniri)
            Gecmis.RemoveRange(GecmisSiniri, Gecmis.Count - GecmisSiniri);
    }
}
