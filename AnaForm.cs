using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;
using System.Windows.Forms;
using static MarkItDownDesktop.Tema;

namespace MarkItDownDesktop;

/// <summary>
/// Microsoft MarkItDown için sürükle-bırak masaüstü arayüzü.
/// Dosyaları arka planda "python -m markitdown" ile Markdown'a çevirir; sonuç bellekte tutulur,
/// kullanıcı isterse önizler, kopyalar ya da seçtiği yere kaydeder.
/// </summary>
public sealed class AnaForm : Form
{
    // ================================================================
    //  Sabitler
    // ================================================================
    private const string Surum = "1.0.0";
    private const string GithubAdresi = "https://github.com/senanurates/MarkItDownDesktop";
    private const string HazirMesaji = "Hazır. Dosyaları sürükleyip bırakarak başla.";

    private static readonly HashSet<string> DesteklenenUzantilar = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".docx", ".pptx", ".xlsx", ".xls", ".html", ".htm",
        ".csv", ".json", ".xml", ".epub", ".txt", ".zip"
    };

    private static readonly Encoding Utf8Bomsuz = new UTF8Encoding(false);

    private sealed record PythonKomutu(string Dosya, string[] OnArgumanlar);

    // ================================================================
    //  Durum
    // ================================================================
    private readonly UygulamaAyarlari ayarlar = UygulamaAyarlari.Yukle();
    private readonly List<(NavButon Buton, Control Sayfa)> gezinme = new();
    private readonly ToolTip ipucu = new();

    private readonly Font satirBaslikFont = new("Segoe UI Semibold", 10F);
    private readonly Font satirAltFont    = new("Segoe UI", 8.75F);
    private readonly Font rozetFont       = new("Segoe UI", 7.5F, FontStyle.Bold);
    private readonly Font hapFont         = new("Segoe UI Semibold", 8.25F);

    private bool surukleniyor;
    private bool birakmaUzerinde;
    private bool calisiyor;
    private PythonKomutu? python;

    // Sayfalar
    private SayfaPaneli anaSayfa = null!;
    private SayfaPaneli gecmisSayfasi = null!;
    private SayfaPaneli hakkindaSayfasi = null!;
    private SayfaPaneli ayarlarSayfasi = null!;

    // Ana sayfa kontrolleri
    private CiftTamponluPanel birakmaAlani = null!;
    private KartListesi dosyaListesi = null!;
    private CiftTamponluPanel bosDurum = null!;
    private Label sayacEtiketi = null!;
    private ModernButon btnEkle = null!;
    private ModernButon btnTemizle = null!;
    private ModernButon btnOnizle = null!;
    private ModernButon btnKopyala = null!;
    private ModernButon btnKaydet = null!;
    private ModernButon btnDonustur = null!;
    private InceIlerleme ilerleme = null!;
    private Label durumEtiketi = null!;
    private HapEtiket motorRozeti = null!;

    // Geçmiş sayfası kontrolleri
    private KartListesi gecmisListesi = null!;
    private CiftTamponluPanel gecmisBos = null!;
    private Label gecmisSayac = null!;
    private ModernButon btnGecmisTemizle = null!;

    // Ayarlar sayfası kontrolleri
    private Label klasorEtiketi = null!;

    // ================================================================
    //  Kurulum
    // ================================================================
    public AnaForm()
    {
        Olcek = DeviceDpi / 96f;

        SuspendLayout();
        AutoScaleMode = AutoScaleMode.None;
        Text = "MarkItDown Desktop";
        Font = new Font("Segoe UI", 9.75F);
        BackColor = IcerikZemin;
        ForeColor = MetinKoyu;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = PS(900, 680);
        Size = PS(1040, 760);
        AllowDrop = true;
        KeyPreview = true;
        DoubleBuffered = true;
        Icon = IkonOlustur();

        var kok = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            BackColor = IcerikZemin
        };
        kok.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, P(184)));
        kok.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        kok.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(kok);

        anaSayfa = AnaSayfayiOlustur();
        gecmisSayfasi = GecmisSayfasiniOlustur();
        hakkindaSayfasi = HakkindaSayfasiniOlustur();
        ayarlarSayfasi = AyarlarSayfasiniOlustur();

        var icerik = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty, BackColor = IcerikZemin };
        icerik.Controls.Add(anaSayfa);
        icerik.Controls.Add(gecmisSayfasi);
        icerik.Controls.Add(hakkindaSayfasi);
        icerik.Controls.Add(ayarlarSayfasi);

        kok.Controls.Add(KenarCubugunuOlustur(), 0, 0);
        kok.Controls.Add(icerik, 1, 0);

        foreach (var kontrol in new Control[] { this, birakmaAlani, dosyaListesi, bosDurum })
        {
            kontrol.DragEnter += Surukle_Enter;
            kontrol.DragOver += Surukle_Enter;
            kontrol.DragLeave += Surukle_Leave;
            kontrol.DragDrop += Surukle_Drop;
        }

        KeyDown += AnaForm_KeyDown;
        Shown += async (_, _) =>
        {
            dosyaListesi.SutunuAyarla();
            await MotoruKontrolEtAsync();
        };
        FormClosing += AnaForm_FormClosing;

        SayfaGoster(anaSayfa);
        ListeDegisti();

        ResumeLayout(false);
        PerformLayout();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        BaslikCubugunuBoya(Handle, KenarCubuk);
    }

    // ================================================================
    //  Sol menü
    // ================================================================
    private Control KenarCubugunuOlustur()
    {
        var panel = new CiftTamponluPanel
        {
            Dock = DockStyle.Fill,
            BackColor = KenarCubuk,
            Margin = Padding.Empty,
            Padding = PP(18, 22, 18, 14)
        };
        panel.Paint += KenarCubugu_Paint;

        var akis = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = Padding.Empty
        };

        var logo = new CiftTamponluPanel
        {
            Size = PS(60, 66),
            BackColor = Color.Transparent,
            Margin = PP(44, 0, 0, 28)
        };
        logo.Paint += (_, e) => LogoCiz(e.Graphics, new Rectangle(P(2), 0, P(56), P(56)), true);
        akis.Controls.Add(logo);

        var ogeler = new (string Metin, string Ikon, Control Sayfa)[]
        {
            ("Ana Sayfa", IkonEv, anaSayfa),
            ("Geçmiş", IkonGecmis, gecmisSayfasi),
            ("Hakkında", IkonBilgi, hakkindaSayfasi),
            ("Ayarlar", IkonAy, ayarlarSayfasi)
        };

        foreach (var (metin, ikon, sayfa) in ogeler)
        {
            var buton = new NavButon(metin, ikon);
            buton.Click += (_, _) => SayfaGoster(sayfa);
            gezinme.Add((buton, sayfa));
            akis.Controls.Add(buton);
        }

        panel.Controls.Add(akis);
        return panel;
    }

    private void KenarCubugu_Paint(object? sender, PaintEventArgs e)
    {
        if (sender is not Control panel) return;

        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        // Sağ kenar çizgisi
        using (var kalem = new Pen(Ayirici))
            g.DrawLine(kalem, panel.Width - 1, 0, panel.Width - 1, panel.Height);

        // Alt köşedeki süsleme (yeterli yer varsa)
        if (panel.Height < P(520)) return;

        int alt = panel.Height;

        using (var firca = new SolidBrush(Color.FromArgb(234, 229, 253)))
            g.FillEllipse(firca, -P(40), alt - P(130), P(180), P(180));
        using (var firca = new SolidBrush(Color.FromArgb(160, 238, 234, 254)))
            g.FillEllipse(firca, P(70), alt - P(90), P(120), P(120));

        // Eğik belge
        var durum = g.Save();
        g.TranslateTransform(P(64), alt - P(84));
        g.RotateTransform(-14f);

        var belge = new Rectangle(-P(26), -P(33), P(52), P(66));
        using (var golgeYolu = YuvarlakDikdortgen(new Rectangle(belge.X + P(3), belge.Y + P(4), belge.Width, belge.Height), P(7)))
        using (var golge = new SolidBrush(Saydam(Vurgu, 30)))
            g.FillPath(golge, golgeYolu);

        using (var yol = YuvarlakDikdortgen(belge, P(7)))
        using (var firca = new SolidBrush(Kart))
        using (var kalem = new Pen(LavantaKoyu, 1.5f))
        {
            g.FillPath(firca, yol);
            g.DrawPath(kalem, yol);
        }

        using (var cizgi = new Pen(LavantaKoyu, 2f * Olcek) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            for (int i = 0; i < 4; i++)
            {
                int y = belge.Top + P(16) + i * P(11);
                int uzunluk = i == 3 ? P(20) : P(32);
                g.DrawLine(cizgi, belge.Left + P(10), y, belge.Left + P(10) + uzunluk, y);
            }
        }
        g.Restore(durum);

        ParlamaCiz(g, VurguAcik, P(108), alt - P(150), P(8));
        ParlamaCiz(g, KesikCizgi, P(124), alt - P(126), P(4));
        ParlamaCiz(g, KesikCizgi, P(24), alt - P(160), P(4));
    }

    private void SayfaGoster(Control sayfa)
    {
        foreach (var (buton, hedef) in gezinme)
        {
            buton.Aktif = ReferenceEquals(hedef, sayfa);
            hedef.Visible = ReferenceEquals(hedef, sayfa);
        }

        // gezinme listesi henüz dolmadıysa (kurulum sırasında) sayfaları doğrudan ayarla
        if (gezinme.Count == 0)
        {
            foreach (var s in new Control[] { anaSayfa, gecmisSayfasi, hakkindaSayfasi, ayarlarSayfasi })
                s.Visible = ReferenceEquals(s, sayfa);
        }

        if (ReferenceEquals(sayfa, gecmisSayfasi)) GecmisiYenile();
    }

    // ================================================================
    //  Ortak arayüz parçaları
    // ================================================================
    private TableLayoutPanel SayfaBasligiOlustur(string baslik, string altBaslik, out FlowLayoutPanel sagAlan)
    {
        var duzen = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.Transparent,
            Margin = PP(0, 0, 0, 20)
        };
        duzen.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        duzen.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var basliklar = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            BackColor = Color.Transparent,
            Margin = Padding.Empty
        };
        basliklar.Controls.Add(new Label
        {
            Text = baslik,
            Font = new Font("Segoe UI", 19F, FontStyle.Bold),
            ForeColor = MetinKoyu,
            BackColor = Color.Transparent,
            AutoSize = true,
            Margin = Padding.Empty
        });
        basliklar.Controls.Add(new Label
        {
            Text = altBaslik,
            ForeColor = MetinGri,
            BackColor = Color.Transparent,
            AutoSize = true,
            Margin = PP(2, 2, 0, 0)
        });

        sagAlan = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = false,
            Anchor = AnchorStyles.Right,
            BackColor = Color.Transparent,
            Margin = Padding.Empty
        };

        duzen.Controls.Add(basliklar, 0, 0);
        duzen.Controls.Add(sagAlan, 1, 0);
        return duzen;
    }

    private TableLayoutPanel KartBasligiOlustur(string ikon, string baslik, out Label sayac, out FlowLayoutPanel butonlar)
    {
        var duzen = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 4,
            RowCount = 1,
            BackColor = Kart,
            Margin = Padding.Empty
        };
        duzen.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        duzen.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        duzen.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        duzen.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var ikonKutusu = new CiftTamponluPanel
        {
            Size = PS(38, 38),
            BackColor = Kart,
            Anchor = AnchorStyles.Left,
            Margin = PP(0, 0, 12, 0)
        };
        ikonKutusu.Paint += (sender, e) =>
        {
            if (sender is not Control kutu) return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var alan = new Rectangle(0, 0, kutu.Width - 1, kutu.Height - 1);
            using var yol = YuvarlakDikdortgen(alan, P(10));
            using var firca = new SolidBrush(Lavanta);
            e.Graphics.FillPath(firca, yol);
            IkonCiz(e.Graphics, ikon, 12.5F, alan, Vurgu);
        };

        var baslikEtiketi = new Label
        {
            Text = baslik,
            Font = new Font("Segoe UI", 12.5F, FontStyle.Bold),
            ForeColor = MetinKoyu,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = Padding.Empty
        };

        sayac = new Label
        {
            ForeColor = MetinSoluk,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = PP(10, 3, 0, 0)
        };

        butonlar = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = false,
            Anchor = AnchorStyles.Right,
            BackColor = Kart,
            Margin = Padding.Empty
        };

        duzen.Controls.Add(ikonKutusu, 0, 0);
        duzen.Controls.Add(baslikEtiketi, 1, 0);
        duzen.Controls.Add(sayac, 2, 0);
        duzen.Controls.Add(butonlar, 3, 0);
        return duzen;
    }

    private static Panel AyiriciOlustur(Padding kenarBosluk) => new()
    {
        Height = 1,
        Dock = DockStyle.Fill,
        BackColor = Ayirici,
        Margin = kenarBosluk
    };

    // ================================================================
    //  Ana sayfa
    // ================================================================
    private SayfaPaneli AnaSayfayiOlustur()
    {
        var sayfa = new SayfaPaneli { ColumnCount = 1, RowCount = 4, Padding = PP(30, 24, 30, 20) };
        sayfa.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        sayfa.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        sayfa.RowStyles.Add(new RowStyle(SizeType.Absolute, P(168)));
        sayfa.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        sayfa.RowStyles.Add(new RowStyle(SizeType.Absolute, P(80)));

        // ---------- Başlık ----------
        var baslik = SayfaBasligiOlustur("MarkItDown Desktop",
            "Belgelerini Markdown'a çevir, LLM'lere daha az token ile yükle.", out var sagAlan);

        motorRozeti = new HapEtiket { Margin = Padding.Empty, Cursor = Cursors.Hand };
        motorRozeti.Ayarla("Kontrol ediliyor…", MetinSoluk);
        motorRozeti.Click += async (_, _) => await MotorRozetiTiklandiAsync();
        ipucu.SetToolTip(motorRozeti, "Python ve MarkItDown kurulum durumu");
        sagAlan.Controls.Add(motorRozeti);
        sayfa.Controls.Add(baslik, 0, 0);

        // ---------- Sürükle-bırak alanı ----------
        birakmaAlani = new CiftTamponluPanel
        {
            Dock = DockStyle.Fill,
            Margin = PP(0, 0, 0, 20),
            Cursor = Cursors.Hand,
            AllowDrop = true,
            BackColor = Color.Transparent
        };
        birakmaAlani.Paint += BirakmaAlani_Paint;
        birakmaAlani.Click += (_, _) => DosyaSec();
        birakmaAlani.MouseEnter += (_, _) => { birakmaUzerinde = true; birakmaAlani.Invalidate(); };
        birakmaAlani.MouseLeave += (_, _) => { birakmaUzerinde = false; birakmaAlani.Invalidate(); };
        sayfa.Controls.Add(birakmaAlani, 0, 1);

        // ---------- Dosyalar kartı ----------
        var kart = new KartPanel { Dock = DockStyle.Fill, Margin = PP(0, 0, 0, 16), Padding = PP(18, 14, 18, 16) };
        var kartDuzen = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Kart,
            Margin = Padding.Empty
        };
        kartDuzen.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        kartDuzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        kartDuzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        kartDuzen.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var kartBaslik = KartBasligiOlustur(IkonKlasor, "Dosyalar", out var sayac, out var kartButonlar);
        sayacEtiketi = sayac;
        btnEkle = new ModernButon("Ekle", IkonEkle, ButonStili.Ikincil, kompakt: true);
        btnTemizle = new ModernButon("Temizle", IkonSil, ButonStili.Ikincil, kompakt: true) { Margin = Padding.Empty };
        kartButonlar.Controls.Add(btnEkle);
        kartButonlar.Controls.Add(btnTemizle);

        var icerik = new Panel { Dock = DockStyle.Fill, BackColor = Kart, Margin = Padding.Empty };

        dosyaListesi = new KartListesi { AllowDrop = true };
        dosyaListesi.DrawItem += DosyaListesi_DrawItem;
        dosyaListesi.SelectedIndexChanged += (_, _) => ButonlariGuncelle();
        dosyaListesi.DoubleClick += (_, _) => SeciliOnizle();
        dosyaListesi.KeyDown += DosyaListesi_KeyDown;

        bosDurum = new CiftTamponluPanel { Dock = DockStyle.Fill, BackColor = Kart, AllowDrop = true, Cursor = Cursors.Hand };
        bosDurum.Paint += (_, e) => BosDurumCiz(e.Graphics, bosDurum.ClientSize,
            "Henüz dosya eklenmedi", "Yukarıdaki alana sürükle ya da “Ekle”ye tıkla.");
        bosDurum.Click += (_, _) => DosyaSec();

        icerik.Controls.Add(dosyaListesi);
        icerik.Controls.Add(bosDurum);

        kartDuzen.Controls.Add(kartBaslik, 0, 0);
        kartDuzen.Controls.Add(AyiriciOlustur(PP(0, 12, 0, 6)), 0, 1);
        kartDuzen.Controls.Add(icerik, 0, 2);
        kart.Controls.Add(kartDuzen);
        sayfa.Controls.Add(kart, 0, 2);

        // ---------- Alt çubuk ----------
        var altKart = new KartPanel { Dock = DockStyle.Fill, Margin = Padding.Empty, Padding = PP(18, 10, 14, 13) };
        var altDuzen = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = Kart,
            Margin = Padding.Empty
        };
        altDuzen.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        altDuzen.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        altDuzen.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        altDuzen.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var bilgiIkonu = new Label
        {
            Text = IkonBilgi,
            Font = new Font(IkonFontAdi, 12F),
            ForeColor = MetinGri,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = PP(0, 0, 10, 0)
        };

        var durumAlani = new TableLayoutPanel
        {
            AutoSize = true,
            ColumnCount = 1,
            RowCount = 2,
            Anchor = AnchorStyles.Left | AnchorStyles.Right,
            BackColor = Kart,
            Margin = PP(0, 0, 14, 0)
        };
        durumAlani.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        durumAlani.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        durumAlani.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        durumEtiketi = new Label
        {
            Text = HazirMesaji,
            ForeColor = MetinOrta,
            AutoSize = false,
            AutoEllipsis = true,
            Height = P(22),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = Padding.Empty
        };
        ilerleme = new InceIlerleme
        {
            Size = PS(260, 6),
            Anchor = AnchorStyles.Left,
            Margin = PP(0, 6, 0, 0),
            Visible = false
        };
        durumAlani.Controls.Add(durumEtiketi, 0, 0);
        durumAlani.Controls.Add(ilerleme, 0, 1);

        var altButonlar = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = false,
            Anchor = AnchorStyles.Right,
            BackColor = Kart,
            Margin = Padding.Empty
        };
        btnOnizle = new ModernButon("Önizle", IkonGoz, ButonStili.Ikincil);
        btnKopyala = new ModernButon("Kopyala", IkonKopyala, ButonStili.Ikincil);
        btnKaydet = new ModernButon("Kaydet…", IkonIndir, ButonStili.Ikincil);
        btnDonustur = new ModernButon("Dönüştür", IkonCevir, ButonStili.Birincil) { Margin = Padding.Empty };
        altButonlar.Controls.Add(btnOnizle);
        altButonlar.Controls.Add(btnKopyala);
        altButonlar.Controls.Add(btnKaydet);
        altButonlar.Controls.Add(btnDonustur);

        ipucu.SetToolTip(btnOnizle, "Seçili dosyanın Markdown çıktısını göster (çift tık)");
        ipucu.SetToolTip(btnKopyala, "Seçili dosyanın Markdown çıktısını panoya kopyala (Ctrl+C)");
        ipucu.SetToolTip(btnKaydet, "Seçili dosyaları kaydet; seçim yoksa hazır olanların tümünü (Ctrl+S)");

        altDuzen.Controls.Add(bilgiIkonu, 0, 0);
        altDuzen.Controls.Add(durumAlani, 1, 0);
        altDuzen.Controls.Add(altButonlar, 2, 0);
        altKart.Controls.Add(altDuzen);
        sayfa.Controls.Add(altKart, 0, 3);

        // ---------- Olaylar ----------
        btnEkle.Click += (_, _) => DosyaSec();
        btnTemizle.Click += (_, _) => ListeyiTemizle();
        btnOnizle.Click += (_, _) => SeciliOnizle();
        btnKopyala.Click += (_, _) => SeciliKopyala();
        btnKaydet.Click += (_, _) => KayitlariKaydet(KaydedilecekKayitlar());
        btnDonustur.Click += async (_, _) => await DonusturAsync();

        return sayfa;
    }

    private void BirakmaAlani_Paint(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var alan = new Rectangle(1, 1, birakmaAlani.Width - 3, birakmaAlani.Height - 3);
        if (alan.Width < P(40) || alan.Height < P(40)) return;

        Color zemin = surukleniyor ? LavantaAcik
                    : birakmaUzerinde ? Color.FromArgb(170, 255, 255, 255)
                    : Color.FromArgb(110, 255, 255, 255);
        Color kenar = surukleniyor ? Vurgu : birakmaUzerinde ? VurguAcik : KesikCizgi;

        using (var yol = YuvarlakDikdortgen(alan, P(16)))
        using (var firca = new SolidBrush(zemin))
        using (var kalem = new Pen(kenar, Math.Max(1.5f, 1.5f * Olcek)) { DashPattern = new[] { 5f, 4f } })
        {
            g.FillPath(firca, yol);
            g.DrawPath(kalem, yol);
        }

        int cx = alan.Left + alan.Width / 2;
        int cy = alan.Top + Math.Max(0, (alan.Height - P(128)) / 2) + P(32);
        int cap = P(64);
        var daire = new Rectangle(cx - cap / 2, cy - cap / 2, cap, cap);

        using (var firca = new SolidBrush(surukleniyor ? LavantaKoyu : Color.FromArgb(232, 226, 253)))
            g.FillEllipse(firca, daire);

        using (var ok = new Pen(Vurgu, 2.6f * Olcek)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        })
        {
            g.DrawLine(ok, cx, cy - P(14), cx, cy + P(6));
            g.DrawLines(ok, new[]
            {
                new Point(cx - P(8), cy - P(2)),
                new Point(cx, cy + P(6)),
                new Point(cx + P(8), cy - P(2))
            });
            g.DrawLine(ok, cx - P(12), cy + P(14), cx + P(12), cy + P(14));
        }

        const TextFormatFlags ortala = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                                       TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;

        string anaMetin = surukleniyor ? "Bırak, listeye ekleyelim" : "Dosyaları buraya sürükleyip bırak";
        using var anaFont = new Font("Segoe UI", 13F, FontStyle.Bold);
        TextRenderer.DrawText(g, anaMetin, anaFont,
            new Rectangle(alan.Left, cy + P(42), alan.Width, P(28)), MetinKoyu, ortala);

        TextRenderer.DrawText(g, "ya da tıklayıp seç  •  PDF, DOCX, PPTX, XLSX, HTML, CSV, EPUB", Font,
            new Rectangle(alan.Left, cy + P(70), alan.Width, P(22)), MetinGri, ortala);
    }

    /// <summary>Boş liste için bulut, belge ve parıltılardan oluşan küçük çizim.</summary>
    private void BosDurumCiz(Graphics g, Size boyut, string baslik, string aciklama)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;

        int cx = boyut.Width / 2;
        int cy = boyut.Height / 2 - P(34);

        // Bulut daireleri
        using (var firca = new SolidBrush(Color.FromArgb(243, 240, 255)))
        {
            g.FillEllipse(firca, cx - P(58), cy - P(58), P(116), P(116));
            g.FillEllipse(firca, cx + P(30), cy - P(6), P(64), P(64));
        }
        using (var firca = new SolidBrush(Color.FromArgb(248, 246, 255)))
        {
            g.FillEllipse(firca, cx - P(104), cy - P(4), P(70), P(70));
            g.FillEllipse(firca, cx + P(40), cy - P(62), P(50), P(50));
        }

        // Belge
        var belge = new Rectangle(cx - P(24), cy - P(34), P(48), P(62));
        using (var golgeYolu = YuvarlakDikdortgen(new Rectangle(belge.X + P(2), belge.Y + P(4), belge.Width, belge.Height), P(7)))
        using (var golge = new SolidBrush(Saydam(Vurgu, 25)))
            g.FillPath(golge, golgeYolu);

        using (var yol = YuvarlakDikdortgen(belge, P(7)))
        using (var firca = new SolidBrush(Kart))
        using (var kalem = new Pen(LavantaKoyu, 1.5f * Olcek))
        {
            g.FillPath(firca, yol);
            g.DrawPath(kalem, yol);
        }

        // Kıvrık köşe
        using (var firca = new SolidBrush(Lavanta))
        {
            g.FillPolygon(firca, new[]
            {
                new Point(belge.Right - P(13), belge.Top + 1),
                new Point(belge.Right - 1, belge.Top + P(13)),
                new Point(belge.Right - P(13), belge.Top + P(13))
            });
        }

        using (var cizgi = new Pen(LavantaKoyu, 2.2f * Olcek) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            for (int i = 0; i < 4; i++)
            {
                int y = belge.Top + P(22) + i * P(9);
                int uzunluk = i switch { 0 => P(18), 3 => P(16), _ => P(28) };
                g.DrawLine(cizgi, belge.Left + P(10), y, belge.Left + P(10) + uzunluk, y);
            }
        }

        // Onay rozeti
        int rozetCap = P(26);
        var rozet = new Rectangle(belge.Right - P(12), belge.Bottom - P(14), rozetCap, rozetCap);
        using (var firca = new LinearGradientBrush(rozet, VurguAcik, VurguKoyu, 45f))
            g.FillEllipse(firca, rozet);
        using (var kenar = new Pen(Color.White, 2f * Olcek))
            g.DrawEllipse(kenar, rozet);
        using (var tik = new Pen(Color.White, 2.2f * Olcek) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
        {
            int rx = rozet.Left + rozet.Width / 2;
            int ry = rozet.Top + rozet.Height / 2;
            g.DrawLines(tik, new[]
            {
                new Point(rx - P(6), ry),
                new Point(rx - P(2), ry + P(4)),
                new Point(rx + P(6), ry - P(4))
            });
        }

        // Parıltılar
        ParlamaCiz(g, VurguAcik, cx - P(80), cy - P(44), P(7));
        ParlamaCiz(g, VurguAcik, cx + P(78), cy - P(6), P(9));
        ParlamaCiz(g, KesikCizgi, cx - P(52), cy + P(40), P(4));
        ParlamaCiz(g, KesikCizgi, cx + P(36), cy - P(62), P(4));

        // Metinler
        const TextFormatFlags ortala = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                                       TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;

        using (var baslikFont = new Font("Segoe UI", 12F, FontStyle.Bold))
            TextRenderer.DrawText(g, baslik, baslikFont,
                new Rectangle(0, cy + P(70), boyut.Width, P(26)), MetinKoyu, ortala);

        TextRenderer.DrawText(g, aciklama, Font,
            new Rectangle(0, cy + P(96), boyut.Width, P(22)), MetinGri, ortala);
    }

    // ================================================================
    //  Liste satırlarının çizimi
    // ================================================================
    private void DosyaListesi_DrawItem(object? sender, DrawListViewItemEventArgs e)
    {
        if (e.Item.Tag is not DosyaKaydi kayit) return;

        string altSatir = kayit.Durum switch
        {
            Durum.Tamam when kayit.KaydedilenYol is not null =>
                $"{BoyutYaz(kayit.Boyut)}   →   {kayit.KaydedilenYol}",
            Durum.Tamam =>
                $"{BoyutYaz(kayit.Boyut)}   ·   {kayit.KarakterSayisi:N0} karakter   ·   ≈ {kayit.TahminiToken:N0} token",
            Durum.Hata =>
                $"{BoyutYaz(kayit.Boyut)}   ·   Ayrıntı için çift tıkla",
            _ =>
                $"{BoyutYaz(kayit.Boyut)}   ·   {Path.GetDirectoryName(kayit.Kaynak)}"
        };

        var (hapMetin, hapRengi) = kayit.Durum switch
        {
            Durum.Bekliyor                                   => ("Bekliyor", MetinGri),
            Durum.Donusturuluyor                             => ("Dönüştürülüyor", Vurgu),
            Durum.Tamam when kayit.KaydedilenYol is not null => ("Kaydedildi", Mavi),
            Durum.Tamam                                      => ("Hazır", Yesil),
            Durum.Uyari                                      => ("Metin yok", Turuncu),
            _                                                => ("Hata", Kirmizi)
        };

        SatirCiz(e.Graphics, e.Bounds, e.Item.Selected, ReferenceEquals(e.Item, dosyaListesi.HoverOge),
            e.ItemIndex < dosyaListesi.Items.Count - 1, kayit.Kaynak, e.Item.Text, altSatir, hapMetin, hapRengi);
    }

    private void GecmisListesi_DrawItem(object? sender, DrawListViewItemEventArgs e)
    {
        if (e.Item.Tag is not GecmisKaydi kayit) return;

        string altSatir = $"{kayit.Tarih:dd.MM.yyyy HH:mm}   ·   {kayit.Karakter:N0} karakter   ·   {kayit.Yol}";
        var (hapMetin, hapRengi) = File.Exists(kayit.Yol) ? ("Göster", Vurgu) : ("Bulunamadı", MetinGri);

        SatirCiz(e.Graphics, e.Bounds, e.Item.Selected, ReferenceEquals(e.Item, gecmisListesi.HoverOge),
            e.ItemIndex < gecmisListesi.Items.Count - 1, kayit.Kaynak, e.Item.Text, altSatir, hapMetin, hapRengi);
    }

    private void SatirCiz(Graphics g, Rectangle r, bool secili, bool uzerinde, bool ayiriciCiz,
        string kaynakYolu, string baslik, string altSatir, string hapMetin, Color hapRengi)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;

        using (var temel = new SolidBrush(Kart))
            g.FillRectangle(temel, r);

        // Seçim / üzerine gelme vurgusu
        if (secili || uzerinde)
        {
            var vurguAlani = new Rectangle(r.Left + P(2), r.Top + P(3), r.Width - P(4) - 1, r.Height - P(6));
            using var yol = YuvarlakDikdortgen(vurguAlani, P(10));
            using var firca = new SolidBrush(secili ? LavantaAcik : Color.FromArgb(251, 250, 255));
            g.FillPath(firca, yol);

            if (secili)
            {
                using var kalem = new Pen(LavantaKoyu);
                g.DrawPath(kalem, yol);
            }
        }
        else if (ayiriciCiz)
        {
            using var cizgi = new Pen(Ayirici);
            g.DrawLine(cizgi, r.Left + P(62), r.Bottom - 1, r.Right - P(8), r.Bottom - 1);
        }

        // Dosya türü rozeti
        int rozetBoyut = P(40);
        var rozet = new Rectangle(r.Left + P(10), r.Top + (r.Height - rozetBoyut) / 2, rozetBoyut, rozetBoyut);
        var rozetRengi = UzantiRengi(kaynakYolu);
        using (var yol = YuvarlakDikdortgen(rozet, P(10)))
        using (var firca = new SolidBrush(Saydam(rozetRengi, 26)))
            g.FillPath(firca, yol);

        string uzanti = Path.GetExtension(kaynakYolu).TrimStart('.').ToUpperInvariant();
        if (uzanti.Length > 4) uzanti = uzanti[..4];
        TextRenderer.DrawText(g, uzanti, rozetFont, rozet, rozetRengi,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        // Durum hapı
        var hapMetinBoyutu = TextRenderer.MeasureText(g, hapMetin, hapFont, Size.Empty, TextFormatFlags.NoPadding);
        int hapYukseklik = P(26);
        int hapGenislik = hapMetinBoyutu.Width + P(32);
        var hap = new Rectangle(r.Right - P(14) - hapGenislik, r.Top + (r.Height - hapYukseklik) / 2,
                                hapGenislik, hapYukseklik);

        using (var yol = YuvarlakDikdortgen(hap, hapYukseklik / 2))
        using (var firca = new SolidBrush(Saydam(hapRengi, 28)))
            g.FillPath(firca, yol);

        int nokta = P(6);
        using (var firca = new SolidBrush(hapRengi))
            g.FillEllipse(firca, hap.Left + P(12), hap.Top + (hap.Height - nokta) / 2, nokta, nokta);

        TextRenderer.DrawText(g, hapMetin, hapFont,
            new Rectangle(hap.Left + P(23), hap.Top, hap.Width - P(23), hap.Height), hapRengi,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);

        // Başlık ve alt satır
        int metinX = rozet.Right + P(14);
        int metinGenislik = Math.Max(0, hap.Left - P(16) - metinX);
        int ortaY = r.Top + r.Height / 2;

        TextRenderer.DrawText(g, baslik, satirBaslikFont,
            new Rectangle(metinX, ortaY - P(22), metinGenislik, P(21)), MetinKoyu,
            TextFormatFlags.Left | TextFormatFlags.Bottom | TextFormatFlags.EndEllipsis |
            TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);

        TextRenderer.DrawText(g, altSatir, satirAltFont,
            new Rectangle(metinX, ortaY + P(2), metinGenislik, P(20)), MetinGri,
            TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.EndEllipsis |
            TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
    }

    private static Color UzantiRengi(string yol) =>
        Path.GetExtension(yol).ToLowerInvariant() switch
        {
            ".pdf" => Color.FromArgb(220, 38, 38),
            ".docx" => Color.FromArgb(37, 99, 235),
            ".pptx" => Color.FromArgb(234, 88, 12),
            ".xlsx" or ".xls" or ".csv" => Color.FromArgb(22, 163, 74),
            ".html" or ".htm" or ".xml" or ".json" => Color.FromArgb(124, 58, 237),
            _ => Color.FromArgb(100, 116, 139)
        };

    // ================================================================
    //  Geçmiş sayfası
    // ================================================================
    private SayfaPaneli GecmisSayfasiniOlustur()
    {
        var sayfa = new SayfaPaneli { ColumnCount = 1, RowCount = 2, Padding = PP(30, 24, 30, 20) };
        sayfa.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        sayfa.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        sayfa.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var baslik = SayfaBasligiOlustur("Geçmiş",
            "Kaydettiğin Markdown dosyaları. Dosyanın yerini açmak için çift tıkla.", out var sagAlan);
        btnGecmisTemizle = new ModernButon("Geçmişi Temizle", IkonSil, ButonStili.Ikincil) { Margin = Padding.Empty };
        btnGecmisTemizle.Click += (_, _) => GecmisiTemizle();
        sagAlan.Controls.Add(btnGecmisTemizle);
        sayfa.Controls.Add(baslik, 0, 0);

        var kart = new KartPanel { Dock = DockStyle.Fill, Margin = Padding.Empty, Padding = PP(18, 14, 18, 16) };
        var kartDuzen = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Kart,
            Margin = Padding.Empty
        };
        kartDuzen.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        kartDuzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        kartDuzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        kartDuzen.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var kartBaslik = KartBasligiOlustur(IkonGecmis, "Kayıtlar", out var sayac, out _);
        gecmisSayac = sayac;

        var icerik = new Panel { Dock = DockStyle.Fill, BackColor = Kart, Margin = Padding.Empty };

        gecmisListesi = new KartListesi { MultiSelect = false };
        gecmisListesi.DrawItem += GecmisListesi_DrawItem;
        gecmisListesi.DoubleClick += (_, _) => SeciliGecmisiAc();
        gecmisListesi.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                SeciliGecmisiAc();
                e.Handled = true;
            }
        };

        gecmisBos = new CiftTamponluPanel { Dock = DockStyle.Fill, BackColor = Kart };
        gecmisBos.Paint += (_, e) => BosDurumCiz(e.Graphics, gecmisBos.ClientSize,
            "Henüz kayıt yok", "Dönüştürdüğün dosyaları kaydettiğinde burada listelenir.");

        icerik.Controls.Add(gecmisListesi);
        icerik.Controls.Add(gecmisBos);

        kartDuzen.Controls.Add(kartBaslik, 0, 0);
        kartDuzen.Controls.Add(AyiriciOlustur(PP(0, 12, 0, 6)), 0, 1);
        kartDuzen.Controls.Add(icerik, 0, 2);
        kart.Controls.Add(kartDuzen);
        sayfa.Controls.Add(kart, 0, 1);

        return sayfa;
    }

    private void GecmisiYenile()
    {
        gecmisListesi.BeginUpdate();
        gecmisListesi.Items.Clear();
        foreach (var kayit in ayarlar.Gecmis)
        {
            gecmisListesi.Items.Add(new ListViewItem(kayit.Ad)
            {
                Tag = kayit,
                ToolTipText = kayit.Yol
            });
        }
        gecmisListesi.EndUpdate();
        gecmisListesi.HoverSifirla();

        bool bos = ayarlar.Gecmis.Count == 0;
        gecmisBos.Visible = bos;
        gecmisListesi.Visible = !bos;
        gecmisSayac.Text = bos ? "" : $"{ayarlar.Gecmis.Count} kayıt";
        btnGecmisTemizle.Enabled = !bos;
        gecmisListesi.SutunuAyarla();
    }

    private void SeciliGecmisiAc()
    {
        if (gecmisListesi.SelectedItems.Count == 0 ||
            gecmisListesi.SelectedItems[0].Tag is not GecmisKaydi kayit) return;

        if (File.Exists(kayit.Yol))
        {
            KlasordeGoster(kayit.Yol);
        }
        else
        {
            MessageBox.Show(this, "Bu dosya taşınmış ya da silinmiş:\n\n" + kayit.Yol, "Dosya bulunamadı",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private void GecmisiTemizle()
    {
        if (ayarlar.Gecmis.Count == 0) return;

        var cevap = MessageBox.Show(this,
            "Geçmiş listesi temizlensin mi?\n\nKaydettiğin dosyalar silinmez, sadece bu liste boşaltılır.",
            "Geçmişi temizle", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (cevap != DialogResult.Yes) return;

        ayarlar.Gecmis.Clear();
        ayarlar.Kaydet();
        GecmisiYenile();
    }

    // ================================================================
    //  Hakkında sayfası
    // ================================================================
    private SayfaPaneli HakkindaSayfasiniOlustur()
    {
        var sayfa = new SayfaPaneli { ColumnCount = 1, RowCount = 2, Padding = PP(30, 24, 30, 20) };
        sayfa.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        sayfa.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        sayfa.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        sayfa.Controls.Add(SayfaBasligiOlustur("Hakkında", "Uygulama ve kullandığı araçlar.", out _), 0, 0);

        var kart = new KartPanel { Dock = DockStyle.Fill, Margin = Padding.Empty, Padding = PP(36, 30, 36, 30) };
        var akis = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            BackColor = Kart,
            Margin = Padding.Empty
        };

        var logo = new CiftTamponluPanel { Size = PS(84, 92), BackColor = Kart, Margin = PP(0, 0, 0, 14) };
        logo.Paint += (_, e) => LogoCiz(e.Graphics, new Rectangle(P(2), 0, P(76), P(76)), true);
        akis.Controls.Add(logo);

        akis.Controls.Add(new Label
        {
            Text = "MarkItDown Desktop",
            Font = new Font("Segoe UI", 18F, FontStyle.Bold),
            ForeColor = MetinKoyu,
            AutoSize = true,
            Margin = Padding.Empty
        });
        akis.Controls.Add(new Label
        {
            Text = $"Sürüm {Surum}",
            ForeColor = MetinGri,
            AutoSize = true,
            Margin = PP(2, 2, 0, 0)
        });
        akis.Controls.Add(new Label
        {
            Text = "PDF, Word, PowerPoint, Excel ve daha birçok belgeyi Markdown'a çeviren masaüstü arayüzü. " +
                   "Markdown çıktısı, belgeleri Claude ve ChatGPT gibi dil modellerine çok daha az token harcayarak " +
                   "yüklemeni sağlar.",
            ForeColor = MetinOrta,
            AutoSize = true,
            MaximumSize = new Size(P(600), 0),
            Margin = PP(2, 18, 0, 22)
        });

        akis.Controls.Add(BilgiSatiri("Dönüştürme motoru", "Microsoft MarkItDown (MIT Lisansı)"));
        akis.Controls.Add(BilgiSatiri("Arayüz", "C#  ·  Windows Forms  ·  .NET"));
        akis.Controls.Add(BilgiSatiri("Gereksinim", "Python 3.10+  ve  pip install \"markitdown[all]\""));
        akis.Controls.Add(BilgiSatiri("Ayar dosyası", "%AppData%\\MarkItDownDesktop\\ayarlar.json"));

        var baglanti = new LinkLabel
        {
            Text = GithubAdresi.Replace("https://", ""),
            LinkColor = Vurgu,
            ActiveLinkColor = VurguKoyu,
            VisitedLinkColor = Vurgu,
            LinkBehavior = LinkBehavior.HoverUnderline,
            Font = new Font("Segoe UI Semibold", 9.75F),
            AutoSize = true,
            Margin = PP(2, 18, 0, 0)
        };
        baglanti.LinkClicked += (_, _) =>
        {
            try { Process.Start(new ProcessStartInfo(GithubAdresi) { UseShellExecute = true }); }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "Bağlantı açılamadı"); }
        };
        akis.Controls.Add(baglanti);

        kart.Controls.Add(akis);
        sayfa.Controls.Add(kart, 0, 1);
        return sayfa;
    }

    private Control BilgiSatiri(string anahtar, string deger)
    {
        var satir = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = false,
            BackColor = Kart,
            Margin = PP(2, 0, 0, 8)
        };
        satir.Controls.Add(new Label
        {
            Text = anahtar,
            Font = new Font("Segoe UI Semibold", 9.75F),
            ForeColor = MetinKoyu,
            AutoSize = true,
            MinimumSize = new Size(P(170), 0),
            Margin = Padding.Empty
        });
        satir.Controls.Add(new Label
        {
            Text = deger,
            ForeColor = MetinGri,
            AutoSize = true,
            Margin = Padding.Empty
        });
        return satir;
    }

    // ================================================================
    //  Ayarlar sayfası
    // ================================================================
    private SayfaPaneli AyarlarSayfasiniOlustur()
    {
        var sayfa = new SayfaPaneli { ColumnCount = 1, RowCount = 2, Padding = PP(30, 24, 30, 20) };
        sayfa.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        sayfa.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        sayfa.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        sayfa.Controls.Add(SayfaBasligiOlustur("Ayarlar", "Kaydetme ve geçmiş tercihleri.", out _), 0, 0);

        var kart = new KartPanel { Dock = DockStyle.Fill, Margin = Padding.Empty, Padding = PP(26, 8, 26, 16) };

        // 1) Konum sor
        var sorAnahtari = new AnahtarDugme { Acik = ayarlar.HerSeferindeSor };
        sorAnahtari.Degisti += (_, _) =>
        {
            ayarlar.HerSeferindeSor = sorAnahtari.Acik;
            ayarlar.Kaydet();
        };

        // 2) Varsayılan klasör
        var klasorButonlari = new FlowLayoutPanel { AutoSize = true, WrapContents = false, BackColor = Kart };
        var btnKlasorSec = new ModernButon("Değiştir…", IkonKlasor, ButonStili.Ikincil, kompakt: true);
        var btnKlasorSifirla = new ModernButon("Sıfırla", "", ButonStili.Hayalet, kompakt: true) { Margin = Padding.Empty };
        klasorButonlari.Controls.Add(btnKlasorSec);
        klasorButonlari.Controls.Add(btnKlasorSifirla);

        // 3) Klasörü aç
        var acAnahtari = new AnahtarDugme { Acik = ayarlar.KaydedinceKlasoruAc };
        acAnahtari.Degisti += (_, _) =>
        {
            ayarlar.KaydedinceKlasoruAc = acAnahtari.Acik;
            ayarlar.Kaydet();
        };

        // 4) Geçmiş
        var gecmisAnahtari = new AnahtarDugme { Acik = ayarlar.GecmisiTut };
        gecmisAnahtari.Degisti += (_, _) =>
        {
            ayarlar.GecmisiTut = gecmisAnahtari.Acik;
            ayarlar.Kaydet();
        };

        var satirlar = new Control[]
        {
            AyarSatiri("Kaydederken konum sor",
                "Kapalıysa dosyalar sormadan doğrudan varsayılan klasöre kaydedilir.", sorAnahtari, out _),
            AyiriciOlustur(Padding.Empty),
            AyarSatiri("Varsayılan kayıt klasörü", "", klasorButonlari, out klasorEtiketi),
            AyiriciOlustur(Padding.Empty),
            AyarSatiri("Kaydettikten sonra klasörü aç",
                "Kayıt bitince dosyanın bulunduğu klasör Dosya Gezgini'nde açılır.", acAnahtari, out _),
            AyiriciOlustur(Padding.Empty),
            AyarSatiri("Geçmişi tut",
                "Kaydettiğin dosyalar Geçmiş sayfasında listelenir.", gecmisAnahtari, out _)
        };

        var liste = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = satirlar.Length + 1,
            BackColor = Kart,
            Margin = Padding.Empty,
            AutoScroll = true
        };
        liste.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < satirlar.Length; i++)
        {
            liste.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            liste.Controls.Add(satirlar[i], 0, i);
        }
        liste.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        KlasorEtiketiniGuncelle();

        btnKlasorSec.Click += (_, _) =>
        {
            using var dialog = new FolderBrowserDialog
            {
                Description = "Markdown dosyalarının varsayılan kayıt klasörünü seç",
                UseDescriptionForTitle = true,
                ShowNewFolderButton = true,
                InitialDirectory = BaslangicKlasoru()
            };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;

            ayarlar.VarsayilanKlasor = dialog.SelectedPath;
            ayarlar.Kaydet();
            KlasorEtiketiniGuncelle();
        };

        btnKlasorSifirla.Click += (_, _) =>
        {
            ayarlar.VarsayilanKlasor = null;
            ayarlar.Kaydet();
            KlasorEtiketiniGuncelle();
        };

        kart.Controls.Add(liste);
        sayfa.Controls.Add(kart, 0, 1);
        return sayfa;
    }

    private Control AyarSatiri(string baslik, string aciklama, Control sagKontrol, out Label aciklamaEtiketi)
    {
        var satir = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Kart,
            Margin = Padding.Empty,
            Padding = PP(0, 16, 0, 16)
        };
        satir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        satir.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var sol = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Kart,
            Margin = PP(0, 0, 24, 0)
        };
        sol.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        sol.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        sol.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        sol.Controls.Add(new Label
        {
            Text = baslik,
            Font = new Font("Segoe UI Semibold", 10.5F),
            ForeColor = MetinKoyu,
            AutoSize = true,
            Margin = Padding.Empty
        }, 0, 0);

        aciklamaEtiketi = new Label
        {
            Text = aciklama,
            ForeColor = MetinGri,
            AutoSize = false,
            AutoEllipsis = true,
            Height = P(22),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = PP(0, 2, 0, 0)
        };
        sol.Controls.Add(aciklamaEtiketi, 0, 1);

        sagKontrol.Anchor = AnchorStyles.Right;
        sagKontrol.Margin = Padding.Empty;

        satir.Controls.Add(sol, 0, 0);
        satir.Controls.Add(sagKontrol, 1, 0);
        return satir;
    }

    private void KlasorEtiketiniGuncelle()
    {
        klasorEtiketi.Text = string.IsNullOrEmpty(ayarlar.VarsayilanKlasor)
            ? "Belirlenmedi (kaydetme penceresi son kullanılan klasörde açılır)"
            : ayarlar.VarsayilanKlasor;
    }

    // ================================================================
    //  Klavye
    // ================================================================
    private void AnaForm_KeyDown(object? sender, KeyEventArgs e)
    {
        if (!anaSayfa.Visible) return;

        if (e.Control && e.KeyCode == Keys.S)
        {
            KayitlariKaydet(KaydedilecekKayitlar());
            e.Handled = e.SuppressKeyPress = true;
        }
        else if (e.Control && e.KeyCode == Keys.O)
        {
            DosyaSec();
            e.Handled = e.SuppressKeyPress = true;
        }
    }

    private void DosyaListesi_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Delete)
        {
            SeciliOgeleriKaldir();
            e.Handled = true;
        }
        else if (e.Control && e.KeyCode == Keys.A)
        {
            foreach (ListViewItem oge in dosyaListesi.Items) oge.Selected = true;
            e.Handled = true;
        }
        else if (e.Control && e.KeyCode == Keys.C)
        {
            SeciliKopyala();
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Enter)
        {
            SeciliOnizle();
            e.Handled = true;
        }
    }

    // ================================================================
    //  Sürükle-bırak
    // ================================================================
    private void Surukle_Enter(object? sender, DragEventArgs e)
    {
        if (!calisiyor && anaSayfa.Visible && e.Data?.GetDataPresent(DataFormats.FileDrop) == true)
        {
            e.Effect = DragDropEffects.Copy;
            if (!surukleniyor)
            {
                surukleniyor = true;
                birakmaAlani.Invalidate();
            }
        }
        else
        {
            e.Effect = DragDropEffects.None;
        }
    }

    private void Surukle_Leave(object? sender, EventArgs e)
    {
        surukleniyor = false;
        birakmaAlani.Invalidate();
    }

    private void Surukle_Drop(object? sender, DragEventArgs e)
    {
        surukleniyor = false;
        birakmaAlani.Invalidate();
        if (calisiyor || !anaSayfa.Visible) return;

        if (e.Data?.GetData(DataFormats.FileDrop) is string[] yollar)
            DosyalariEkle(yollar);
    }

    // ================================================================
    //  Listeye dosya ekleme / silme
    // ================================================================
    private void DosyaSec()
    {
        if (calisiyor) return;

        using var dialog = new OpenFileDialog
        {
            Title = "Dönüştürülecek dosyaları seç",
            Multiselect = true,
            Filter = "Desteklenen dosyalar|" +
                     string.Join(";", DesteklenenUzantilar.Select(u => "*" + u)) +
                     "|Tüm dosyalar|*.*"
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
            DosyalariEkle(dialog.FileNames);
    }

    private void DosyalariEkle(IEnumerable<string> yollar)
    {
        var mevcutKaynaklar = Kayitlar().Select(k => k.Kaynak).ToHashSet(StringComparer.OrdinalIgnoreCase);

        int eklenen = 0, atlanan = 0;
        dosyaListesi.BeginUpdate();

        foreach (var yol in YollariGenislet(yollar))
        {
            if (!DesteklenenUzantilar.Contains(Path.GetExtension(yol)) || !mevcutKaynaklar.Add(yol))
            {
                atlanan++;
                continue;
            }

            long boyut = 0;
            try { boyut = new FileInfo(yol).Length; } catch { /* boyut okunamazsa 0 göster */ }

            dosyaListesi.Items.Add(new ListViewItem(Path.GetFileName(yol))
            {
                Tag = new DosyaKaydi(yol, boyut),
                ToolTipText = yol
            });
            eklenen++;
        }

        dosyaListesi.EndUpdate();
        ListeDegisti();

        if (eklenen == 0 && atlanan > 0)
            DurumMesaji("Eklenecek yeni dosya yok (desteklenmeyen tür ya da zaten listede).");
        else if (atlanan > 0)
            DurumMesaji($"{eklenen} dosya eklendi, {atlanan} dosya atlandı (desteklenmeyen tür ya da zaten listede).");
        else if (eklenen > 0)
            DurumMesaji($"{eklenen} dosya eklendi. Başlamak için “Dönüştür”e bas.");
    }

    private static IEnumerable<string> YollariGenislet(IEnumerable<string> yollar)
    {
        foreach (var yol in yollar)
        {
            if (Directory.Exists(yol))
            {
                string[] icerik;
                try { icerik = Directory.GetFiles(yol, "*", SearchOption.AllDirectories); }
                catch { continue; }

                foreach (var dosya in icerik)
                    yield return dosya;
            }
            else if (File.Exists(yol))
            {
                yield return yol;
            }
        }
    }

    private void ListeyiTemizle()
    {
        if (calisiyor || dosyaListesi.Items.Count == 0) return;

        if (Kayitlar().Any(k => k.Durum == Durum.Tamam && k.KaydedilenYol is null))
        {
            var cevap = MessageBox.Show(this,
                "Kaydedilmemiş dönüştürmeler var. Liste temizlenirse bu çıktılar kaybolacak.\n\nYine de temizlensin mi?",
                "Listeyi temizle", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (cevap == DialogResult.No) return;
        }

        dosyaListesi.Items.Clear();
        ListeDegisti();
        DurumMesaji("Liste temizlendi.");
    }

    private void SeciliOgeleriKaldir()
    {
        if (calisiyor || dosyaListesi.SelectedItems.Count == 0) return;

        dosyaListesi.BeginUpdate();
        foreach (var oge in dosyaListesi.SelectedItems.Cast<ListViewItem>().ToList())
            dosyaListesi.Items.Remove(oge);
        dosyaListesi.EndUpdate();

        ListeDegisti();
    }

    private void ListeDegisti()
    {
        int adet = dosyaListesi.Items.Count;
        bool bos = adet == 0;

        dosyaListesi.HoverSifirla();
        bosDurum.Visible = bos;
        dosyaListesi.Visible = !bos;
        sayacEtiketi.Text = bos ? "" : $"{adet} dosya";

        dosyaListesi.SutunuAyarla();
        ButonlariGuncelle();
    }

    // ================================================================
    //  Python / MarkItDown kontrolü
    // ================================================================
    private async Task MotoruKontrolEtAsync()
    {
        motorRozeti.Ayarla("Kontrol ediliyor…", MetinSoluk);
        python = await PythonBulAsync();

        if (python is null)
            motorRozeti.Ayarla("MarkItDown bulunamadı", Kirmizi);
        else
            motorRozeti.Ayarla("MarkItDown hazır", Yesil);
    }

    private async Task MotorRozetiTiklandiAsync()
    {
        if (python is not null) return;

        await MotoruKontrolEtAsync();
        if (python is null) KurulumMesajiGoster();
    }

    private void KurulumMesajiGoster() =>
        MessageBox.Show(this,
            "Python veya MarkItDown bulunamadı.\n\n" +
            "Terminalde şu komutu çalıştırıp uygulamayı yeniden dene:\n\n" +
            "pip install \"markitdown[all]\"",
            "MarkItDown bulunamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    // ================================================================
    //  Dönüştürme (sonuç diske yazılmaz, bellekte tutulur)
    // ================================================================
    private async Task DonusturAsync()
    {
        if (calisiyor) return;

        var hedefler = dosyaListesi.Items.Cast<ListViewItem>()
            .Where(o => ((DosyaKaydi)o.Tag!).Durum is Durum.Bekliyor or Durum.Hata)
            .ToList();
        if (hedefler.Count == 0) return;

        calisiyor = true;
        ButonlariGuncelle();

        try
        {
            if (python is null)
            {
                DurumMesaji("Python ve MarkItDown kontrol ediliyor…");
                await MotoruKontrolEtAsync();
            }

            if (python is null)
            {
                DurumMesaji("MarkItDown bulunamadı.");
                KurulumMesajiGoster();
                return;
            }

            ilerleme.Maksimum = hedefler.Count;
            ilerleme.Deger = 0;
            ilerleme.Visible = true;

            int basarili = 0, uyari = 0, hatali = 0;

            for (int i = 0; i < hedefler.Count; i++)
            {
                var oge = hedefler[i];
                var kayit = (DosyaKaydi)oge.Tag!;

                DurumMesaji($"Dönüştürülüyor ({i + 1}/{hedefler.Count}): {Path.GetFileName(kayit.Kaynak)}");
                DurumYaz(oge, Durum.Donusturuluyor);
                oge.EnsureVisible();

                var (durum, mesaj, markdown) = await DosyaDonusturAsync(python, kayit);
                kayit.Markdown = markdown;
                kayit.KaydedilenYol = null;
                DurumYaz(oge, durum, mesaj);

                switch (durum)
                {
                    case Durum.Tamam: basarili++; break;
                    case Durum.Uyari: uyari++; break;
                    default: hatali++; break;
                }

                ilerleme.Deger = i + 1;
            }

            var ozet = new List<string> { $"{basarili} dosya hazır" };
            if (uyari > 0) ozet.Add($"{uyari} dosyada metin bulunamadı");
            if (hatali > 0) ozet.Add($"{hatali} dosyada hata");
            DurumMesaji(string.Join(", ", ozet) + ". Önizlemek için çift tıkla, kaydetmek için “Kaydet”e bas.");
        }
        catch (Exception ex)
        {
            DurumMesaji("Beklenmeyen bir hata oluştu.");
            MessageBox.Show(this, ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            calisiyor = false;
            ilerleme.Visible = false;
            ButonlariGuncelle();
            dosyaListesi.Invalidate();
        }
    }

    private static async Task<(Durum Durum, string Mesaj, string? Markdown)> DosyaDonusturAsync(
        PythonKomutu py, DosyaKaydi kayit)
    {
        if (!File.Exists(kayit.Kaynak))
            return (Durum.Hata, "Dosya bulunamadı: " + kayit.Kaynak, null);

        // -o verilmediği için MarkItDown çıktıyı diske değil standart çıktıya yazar
        var argumanlar = new List<string>(py.OnArgumanlar) { "-m", "markitdown", kayit.Kaynak };
        var (kod, cikti, hata) = await KomutCalistirAsync(py.Dosya, argumanlar);

        if (kod != 0)
            return (Durum.Hata, SonSatirlar(hata), null);

        if (string.IsNullOrWhiteSpace(cikti))
            return (Durum.Uyari,
                "Dosyadan metin çıkarılamadı. Taranmış (görüntü) bir PDF olabilir; bunun için OCR gerekir.", null);

        return (Durum.Tamam, $"{cikti.Length:N0} karakter", cikti);
    }

    private static async Task<PythonKomutu?> PythonBulAsync()
    {
        var adaylar = new[]
        {
            new PythonKomutu("python", Array.Empty<string>()),
            new PythonKomutu("py", new[] { "-3" }),
            new PythonKomutu("python3", Array.Empty<string>())
        };

        foreach (var aday in adaylar)
        {
            var argumanlar = new List<string>(aday.OnArgumanlar) { "-c", "import markitdown" };
            var (kod, _, _) = await KomutCalistirAsync(aday.Dosya, argumanlar);
            if (kod == 0) return aday;
        }

        return null;
    }

    private static async Task<(int Kod, string Cikti, string Hata)> KomutCalistirAsync(
        string dosya, IEnumerable<string> argumanlar)
    {
        var bilgi = new ProcessStartInfo(dosya)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        // ArgumentList boşluklu ve Türkçe karakterli yolları kendisi doğru şekilde tırnaklar
        foreach (var arguman in argumanlar)
            bilgi.ArgumentList.Add(arguman);

        bilgi.Environment["PYTHONUTF8"] = "1";
        bilgi.Environment["PYTHONIOENCODING"] = "utf-8";

        try
        {
            using var islem = Process.Start(bilgi);
            if (islem is null) return (-1, "", "İşlem başlatılamadı.");

            var ciktiGorevi = islem.StandardOutput.ReadToEndAsync();
            var hataGorevi = islem.StandardError.ReadToEndAsync();
            await islem.WaitForExitAsync();

            return (islem.ExitCode, await ciktiGorevi, await hataGorevi);
        }
        catch (Win32Exception ex)
        {
            // Komut bulunamadı (ör. python PATH'te değil)
            return (-1, "", ex.Message);
        }
    }

    // ================================================================
    //  Önizleme, kopyalama, kaydetme
    // ================================================================
    private void SeciliOnizle()
    {
        var kayit = SeciliKayit();
        if (kayit is null) return;

        switch (kayit.Durum)
        {
            case Durum.Hata:
                MessageBox.Show(this, kayit.Detay ?? "Bilinmeyen hata.", "Dönüştürme hatası",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;

            case Durum.Uyari:
                MessageBox.Show(this, kayit.Detay ?? "Dosyadan metin çıkarılamadı.", "Metin bulunamadı",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;

            case Durum.Tamam when kayit.Markdown is not null:
                using (var onizleme = new OnizlemeForm(kayit, TekDosyaKaydet))
                    onizleme.ShowDialog(this);
                return;
        }
    }

    private void SeciliKopyala()
    {
        var kayit = SeciliKayit();
        if (kayit is null || kayit.Durum != Durum.Tamam || string.IsNullOrEmpty(kayit.Markdown)) return;

        try
        {
            Clipboard.SetText(kayit.Markdown);
            DurumMesaji($"Panoya kopyalandı: {kayit.MdAdi} ({kayit.KarakterSayisi:N0} karakter). Claude'a yapıştırabilirsin.");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Kopyalanamadı", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>Seçili hazır dosyalar; seçimde hazır dosya yoksa hazır olanların tümü.</summary>
    private List<DosyaKaydi> KaydedilecekKayitlar()
    {
        var seciliHazir = dosyaListesi.SelectedItems.Cast<ListViewItem>()
            .Select(o => (DosyaKaydi)o.Tag!)
            .Where(k => k.Durum == Durum.Tamam && k.Markdown is not null)
            .ToList();

        return seciliHazir.Count > 0
            ? seciliHazir
            : Kayitlar().Where(k => k.Durum == Durum.Tamam && k.Markdown is not null).ToList();
    }

    private string BaslangicKlasoru()
    {
        if (!string.IsNullOrEmpty(ayarlar.VarsayilanKlasor) && Directory.Exists(ayarlar.VarsayilanKlasor))
            return ayarlar.VarsayilanKlasor;
        if (!string.IsNullOrEmpty(ayarlar.SonKlasor) && Directory.Exists(ayarlar.SonKlasor))
            return ayarlar.SonKlasor;
        return Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
    }

    /// <summary>"Konum sor" kapalıysa ve geçerli bir varsayılan klasör varsa sormadan kaydedilir.</summary>
    private bool DogrudanKaydedilebilir =>
        !ayarlar.HerSeferindeSor &&
        !string.IsNullOrEmpty(ayarlar.VarsayilanKlasor) &&
        Directory.Exists(ayarlar.VarsayilanKlasor);

    private void KayitlariKaydet(List<DosyaKaydi> kayitlar)
    {
        if (calisiyor || kayitlar.Count == 0) return;

        if (kayitlar.Count == 1)
        {
            TekDosyaKaydet(kayitlar[0], this);
            return;
        }

        string klasor;
        if (DogrudanKaydedilebilir)
        {
            klasor = ayarlar.VarsayilanKlasor!;
        }
        else
        {
            using var dialog = new FolderBrowserDialog
            {
                Description = $"{kayitlar.Count} Markdown dosyasının kaydedileceği klasörü seç",
                UseDescriptionForTitle = true,
                ShowNewFolderButton = true,
                InitialDirectory = BaslangicKlasoru()
            };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            klasor = dialog.SelectedPath;
        }

        int basarili = 0;
        var hatalar = new List<string>();

        foreach (var kayit in kayitlar)
        {
            try
            {
                string hedef = BenzersizYol(Path.Combine(klasor, kayit.MdAdi));
                File.WriteAllText(hedef, kayit.Markdown, Utf8Bomsuz);
                KayitTamamlandi(kayit, hedef);
                basarili++;
            }
            catch (Exception ex)
            {
                hatalar.Add($"{kayit.MdAdi}: {ex.Message}");
            }
        }

        ayarlar.Kaydet();
        dosyaListesi.Invalidate();
        DurumMesaji($"{basarili}/{kayitlar.Count} dosya kaydedildi → {klasor}");

        if (basarili > 0 && ayarlar.KaydedinceKlasoruAc)
            KlasoruAc(klasor);

        if (hatalar.Count > 0)
            MessageBox.Show(this, string.Join("\n", hatalar), "Bazı dosyalar kaydedilemedi",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private bool TekDosyaKaydet(DosyaKaydi kayit, IWin32Window sahip)
    {
        if (kayit.Markdown is null) return false;

        string hedef;
        if (DogrudanKaydedilebilir)
        {
            hedef = BenzersizYol(Path.Combine(ayarlar.VarsayilanKlasor!, kayit.MdAdi));
        }
        else
        {
            using var dialog = new SaveFileDialog
            {
                Title = "Markdown dosyasını kaydet",
                FileName = kayit.MdAdi,
                DefaultExt = "md",
                AddExtension = true,
                OverwritePrompt = true,
                Filter = "Markdown dosyası (*.md)|*.md|Metin dosyası (*.txt)|*.txt",
                InitialDirectory = BaslangicKlasoru()
            };
            if (dialog.ShowDialog(sahip) != DialogResult.OK) return false;
            hedef = dialog.FileName;
        }

        try
        {
            File.WriteAllText(hedef, kayit.Markdown, Utf8Bomsuz);
        }
        catch (Exception ex)
        {
            MessageBox.Show(sahip, ex.Message, "Kaydedilemedi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }

        KayitTamamlandi(kayit, hedef);
        ayarlar.Kaydet();
        dosyaListesi.Invalidate();
        DurumMesaji($"Kaydedildi → {hedef}");

        if (ayarlar.KaydedinceKlasoruAc)
            KlasordeGoster(hedef);

        return true;
    }

    private void KayitTamamlandi(DosyaKaydi kayit, string hedef)
    {
        kayit.KaydedilenYol = hedef;
        ayarlar.SonKlasor = Path.GetDirectoryName(hedef);

        if (ayarlar.GecmisiTut)
        {
            ayarlar.GecmiseEkle(new GecmisKaydi
            {
                Ad = Path.GetFileName(hedef),
                Kaynak = kayit.Kaynak,
                Yol = hedef,
                Tarih = DateTime.Now,
                Karakter = kayit.KarakterSayisi
            });
        }
    }

    private static string BenzersizYol(string yol)
    {
        if (!File.Exists(yol)) return yol;

        string klasor = Path.GetDirectoryName(yol) ?? "";
        string ad = Path.GetFileNameWithoutExtension(yol);
        string uzanti = Path.GetExtension(yol);

        for (int i = 2; ; i++)
        {
            string aday = Path.Combine(klasor, $"{ad} ({i}){uzanti}");
            if (!File.Exists(aday)) return aday;
        }
    }

    private static void KlasordeGoster(string dosyaYolu)
    {
        try { Process.Start("explorer.exe", $"/select,\"{dosyaYolu}\""); }
        catch { /* Dosya Gezgini açılamazsa sessizce geç */ }
    }

    private static void KlasoruAc(string klasor)
    {
        try { Process.Start("explorer.exe", $"\"{klasor}\""); }
        catch { /* Dosya Gezgini açılamazsa sessizce geç */ }
    }

    // ================================================================
    //  Yardımcılar
    // ================================================================
    private IEnumerable<DosyaKaydi> Kayitlar() =>
        dosyaListesi.Items.Cast<ListViewItem>().Select(o => (DosyaKaydi)o.Tag!);

    private DosyaKaydi? SeciliKayit() =>
        dosyaListesi.SelectedItems.Count > 0 ? (DosyaKaydi)dosyaListesi.SelectedItems[0].Tag! : null;

    private void ButonlariGuncelle()
    {
        var secili = SeciliKayit();
        bool seciliHazir = secili?.Durum == Durum.Tamam;
        bool bekleyenVar = Kayitlar().Any(k => k.Durum is Durum.Bekliyor or Durum.Hata);
        bool hazirVar = Kayitlar().Any(k => k.Durum == Durum.Tamam);

        btnEkle.Enabled = !calisiyor;
        btnTemizle.Enabled = !calisiyor && dosyaListesi.Items.Count > 0;
        btnDonustur.Enabled = !calisiyor && bekleyenVar;
        btnOnizle.Enabled = !calisiyor && seciliHazir;
        btnKopyala.Enabled = !calisiyor && seciliHazir;
        btnKaydet.Enabled = !calisiyor && hazirVar;
        birakmaAlani.Cursor = calisiyor ? Cursors.Default : Cursors.Hand;
    }

    private void DurumYaz(ListViewItem oge, Durum durum, string? detay = null)
    {
        var kayit = (DosyaKaydi)oge.Tag!;
        kayit.Durum = durum;
        if (detay is not null) kayit.Detay = detay;

        oge.ToolTipText = kayit.Detay is null ? kayit.Kaynak : $"{kayit.Kaynak}\n{kayit.Detay}";
        if (oge.ListView is not null) dosyaListesi.Invalidate(oge.Bounds);
    }

    private void DurumMesaji(string mesaj) => durumEtiketi.Text = mesaj;

    private static string BoyutYaz(long bayt) => bayt switch
    {
        < 1024 => $"{bayt} B",
        < 1024 * 1024 => $"{bayt / 1024.0:0.#} KB",
        _ => $"{bayt / (1024.0 * 1024.0):0.#} MB"
    };

    private static string SonSatirlar(string metin, int adet = 3)
    {
        var satirlar = metin.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return satirlar.Length == 0 ? "Bilinmeyen hata." : string.Join("\n", satirlar.TakeLast(adet));
    }

    private void AnaForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        string? soru = null;

        if (calisiyor)
            soru = "Dönüştürme devam ediyor. Yine de çıkmak istiyor musun?";
        else if (Kayitlar().Any(k => k.Durum == Durum.Tamam && k.KaydedilenYol is null))
            soru = "Kaydedilmemiş dönüştürmeler var. Çıkarsan bu çıktılar kaybolacak.\n\nYine de çıkmak istiyor musun?";

        if (soru is null) return;

        var cevap = MessageBox.Show(this, soru, "Çıkış", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (cevap == DialogResult.No) e.Cancel = true;
    }
}
