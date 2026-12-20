using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MarkItDownDesktop;

/// <summary>
/// Uygulamanın renkleri, simgeleri, ölçek yardımcıları ve ortak çizim fonksiyonları.
/// </summary>
internal static class Tema
{
    // ================================================================
    //  Ekran ölçeği (%100 = 1.0, %125 = 1.25 ...)
    // ================================================================
    public static float Olcek { get; set; } = 1f;

    public static int P(int deger) => (int)Math.Round(deger * Olcek);
    public static Padding PP(int sol, int ust, int sag, int alt) => new(P(sol), P(ust), P(sag), P(alt));
    public static Size PS(int genislik, int yukseklik) => new(P(genislik), P(yukseklik));

    // ================================================================
    //  Renkler (açık lavanta tema)
    // ================================================================
    public static readonly Color KenarCubuk   = Color.FromArgb(243, 241, 252);
    public static readonly Color IcerikZemin  = Color.FromArgb(249, 248, 254);
    public static readonly Color Kart         = Color.White;
    public static readonly Color KartKenar    = Color.FromArgb(231, 227, 247);
    public static readonly Color Ayirici      = Color.FromArgb(240, 237, 251);
    public static readonly Color Lavanta      = Color.FromArgb(237, 233, 254);
    public static readonly Color LavantaAcik  = Color.FromArgb(246, 244, 255);
    public static readonly Color LavantaKoyu  = Color.FromArgb(221, 214, 254);
    public static readonly Color KesikCizgi   = Color.FromArgb(196, 181, 253);
    public static readonly Color Vurgu        = Color.FromArgb(109, 77, 236);
    public static readonly Color VurguAcik    = Color.FromArgb(139, 108, 250);
    public static readonly Color VurguKoyu    = Color.FromArgb(88, 56, 210);
    public static readonly Color VurguPasif   = Color.FromArgb(207, 199, 247);
    public static readonly Color MetinKoyu    = Color.FromArgb(30, 27, 58);
    public static readonly Color MetinOrta    = Color.FromArgb(72, 69, 104);
    public static readonly Color MetinGri     = Color.FromArgb(107, 104, 133);
    public static readonly Color MetinSoluk   = Color.FromArgb(163, 160, 186);
    public static readonly Color Yesil        = Color.FromArgb(22, 163, 74);
    public static readonly Color Kirmizi      = Color.FromArgb(220, 38, 38);
    public static readonly Color Turuncu      = Color.FromArgb(217, 119, 6);
    public static readonly Color Mavi         = Color.FromArgb(2, 132, 199);

    public static Color Saydam(Color renk, int alfa) => Color.FromArgb(alfa, renk);

    // ================================================================
    //  Segoe MDL2 Assets simgeleri (Windows 10/11'de hazır gelir)
    // ================================================================
    public const string IkonEv      = "\uE80F";
    public const string IkonGecmis  = "\uE81C";
    public const string IkonBilgi   = "\uE946";
    public const string IkonAy      = "\uE708";
    public const string IkonDisli   = "\uE713";
    public const string IkonKlasor  = "\uE8B7";
    public const string IkonEkle    = "\uE710";
    public const string IkonSil     = "\uE74D";
    public const string IkonGoz     = "\uE7B3";
    public const string IkonKopyala = "\uE8C8";
    public const string IkonIndir   = "\uE896";
    public const string IkonCevir   = "\uE895";

    public const string IkonFontAdi = "Segoe MDL2 Assets";

    // ================================================================
    //  Çizim yardımcıları
    // ================================================================
    public static GraphicsPath YuvarlakDikdortgen(Rectangle r, int yaricap)
    {
        var yol = new GraphicsPath();
        int d = Math.Min(yaricap * 2, Math.Min(r.Width, r.Height));

        if (d <= 1)
        {
            yol.AddRectangle(r);
            return yol;
        }

        yol.AddArc(r.Left, r.Top, d, d, 180, 90);
        yol.AddArc(r.Right - d, r.Top, d, d, 270, 90);
        yol.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        yol.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
        yol.CloseFigure();
        return yol;
    }

    /// <summary>Dört köşeli parıltı yıldızı.</summary>
    public static void ParlamaCiz(Graphics g, Color renk, float cx, float cy, float yaricap)
    {
        float ic = yaricap * 0.28f;
        var noktalar = new[]
        {
            new PointF(cx, cy - yaricap),
            new PointF(cx + ic, cy - ic),
            new PointF(cx + yaricap, cy),
            new PointF(cx + ic, cy + ic),
            new PointF(cx, cy + yaricap),
            new PointF(cx - ic, cy + ic),
            new PointF(cx - yaricap, cy),
            new PointF(cx - ic, cy - ic)
        };

        using var firca = new SolidBrush(renk);
        g.FillPolygon(firca, noktalar);
    }

    /// <summary>Mor degrade "M↓" logosu.</summary>
    public static void LogoCiz(Graphics g, Rectangle r, bool golgeli)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        int yaricap = Math.Max(2, r.Width / 4);

        if (golgeli)
        {
            var golgeAlani = new Rectangle(r.X + r.Width / 10, r.Y + r.Height / 8, r.Width - r.Width / 5, r.Height);
            using var golgeYolu = YuvarlakDikdortgen(golgeAlani, yaricap);
            using var golgeFircasi = new SolidBrush(Saydam(Vurgu, 45));
            g.FillPath(golgeFircasi, golgeYolu);
        }

        using var yol = YuvarlakDikdortgen(r, yaricap);
        using var firca = new LinearGradientBrush(r, VurguAcik, VurguKoyu, 45f);
        g.FillPath(firca, yol);

        using var font = new Font("Segoe UI", r.Height * 0.36f, FontStyle.Bold, GraphicsUnit.Pixel);
        using var bicim = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString("M↓", font, Brushes.White, new RectangleF(r.X, r.Y + 1, r.Width, r.Height), bicim);
    }

    /// <summary>Simgeyi bir alanın ortasına çizer.</summary>
    public static void IkonCiz(Graphics g, string ikon, float punto, Rectangle alan, Color renk)
    {
        using var font = new Font(IkonFontAdi, punto);
        TextRenderer.DrawText(g, ikon, font, alan, renk,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    public static void CiftTamponla(Control kontrol) =>
        typeof(Control).GetProperty("DoubleBuffered",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?
            .SetValue(kontrol, true);

    // ================================================================
    //  Windows API
    // ================================================================
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr handle);

    /// <summary>Windows 11'de başlık çubuğunu verilen renge boyar (Windows 10'da etkisizdir).</summary>
    public static void BaslikCubugunuBoya(IntPtr hwnd, Color renk)
    {
        try
        {
            int zemin = ColorTranslator.ToWin32(renk);
            DwmSetWindowAttribute(hwnd, 35, ref zemin, sizeof(int));
            int yazi = ColorTranslator.ToWin32(MetinKoyu);
            DwmSetWindowAttribute(hwnd, 36, ref yazi, sizeof(int));
        }
        catch (DllNotFoundException) { }
        catch (EntryPointNotFoundException) { }
    }

    /// <summary>Logodan pencere simgesi üretir.</summary>
    public static Icon IkonOlustur()
    {
        using var bitmap = new Bitmap(64, 64);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.Clear(Color.Transparent);
            LogoCiz(g, new Rectangle(2, 2, 60, 60), false);
        }

        IntPtr tutamac = bitmap.GetHicon();
        try
        {
            using var gecici = Icon.FromHandle(tutamac);
            return (Icon)gecici.Clone();
        }
        finally
        {
            DestroyIcon(tutamac);
        }
    }
}
