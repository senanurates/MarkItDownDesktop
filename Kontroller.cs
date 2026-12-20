using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using static MarkItDownDesktop.Tema;

namespace MarkItDownDesktop;

internal enum ButonStili { Birincil, Ikincil, Hayalet }

/// <summary>Titremeden çizim yapan panel.</summary>
internal class CiftTamponluPanel : Panel
{
    public CiftTamponluPanel()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
    }
}

/// <summary>Sağ üstünde dekoratif lavanta daireler olan sayfa zemini.</summary>
internal sealed class SayfaPaneli : TableLayoutPanel
{
    public SayfaPaneli()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = IcerikZemin;
        Dock = DockStyle.Fill;
        Margin = Padding.Empty;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        using (var firca = new SolidBrush(Color.FromArgb(90, 233, 228, 253)))
            g.FillEllipse(firca, Width - P(470), -P(230), P(300), P(300));

        using (var firca = new SolidBrush(Color.FromArgb(150, 236, 232, 253)))
            g.FillEllipse(firca, Width - P(260), -P(170), P(340), P(340));

        using (var firca = new SolidBrush(Color.FromArgb(110, 240, 236, 254)))
            g.FillEllipse(firca, Width - P(120), P(70), P(90), P(90));
    }
}

/// <summary>Yuvarlak köşeli, hafif gölgeli beyaz kart.</summary>
internal sealed class KartPanel : Panel
{
    public KartPanel()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        SetStyle(ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Width < 10 || Height < 10) return;

        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        int yaricap = P(14);
        int golge = P(3);

        using (var golgeYolu = YuvarlakDikdortgen(new Rectangle(0, golge, Width - 1, Height - 1 - golge), yaricap))
        using (var golgeFircasi = new SolidBrush(Saydam(Vurgu, 14)))
            g.FillPath(golgeFircasi, golgeYolu);

        using var yol = YuvarlakDikdortgen(new Rectangle(0, 0, Width - 1, Height - 1 - golge), yaricap);
        using var firca = new SolidBrush(Kart);
        using var kalem = new Pen(KartKenar);
        g.FillPath(firca, yol);
        g.DrawPath(kalem, yol);
    }
}

/// <summary>Yuvarlak köşeli, simgeli, üzerine gelince renk değiştiren buton.</summary>
internal sealed class ModernButon : Control
{
    private static readonly Font IkonFontu = new(IkonFontAdi, 10.5F);

    private readonly ButonStili stil;
    private readonly string ikon;
    private readonly bool kompakt;
    private bool uzerinde;
    private bool basili;

    public ModernButon(string metin, string ikon, ButonStili stil, bool kompakt = false)
    {
        this.stil = stil;
        this.ikon = ikon;
        this.kompakt = kompakt;

        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor, true);
        SetStyle(ControlStyles.Selectable, false);

        BackColor = Color.Transparent;
        Font = new Font("Segoe UI Semibold", 9.75F);
        Text = metin;
        Cursor = Cursors.Hand;
        Margin = new Padding(0, 0, P(10), 0);

        var metinBoyutu = TextRenderer.MeasureText(metin, Font, Size.Empty, TextFormatFlags.NoPadding);
        int ikonAlani = string.IsNullOrEmpty(ikon) ? 0 : P(26);
        int yatayBosluk = stil == ButonStili.Birincil ? P(26) : kompakt ? P(14) : P(18);
        Size = new Size(metinBoyutu.Width + ikonAlani + yatayBosluk * 2, kompakt ? P(36) : P(42));
    }

    protected override void OnMouseEnter(EventArgs e) { uzerinde = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { uzerinde = false; basili = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left) { basili = true; Invalidate(); }
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        basili = false;
        Invalidate();
        base.OnMouseUp(e);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        uzerinde = false;
        basili = false;
        Cursor = Enabled ? Cursors.Hand : Cursors.Default;
        Invalidate();
        base.OnEnabledChanged(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var alan = new Rectangle(0, 0, Width - 1, Height - 1);
        Color yazi, ikonRengi;

        using (var yol = YuvarlakDikdortgen(alan, P(10)))
        {
            switch (stil)
            {
                case ButonStili.Birincil:
                    if (Enabled)
                    {
                        Color c1 = basili ? VurguKoyu : uzerinde ? Color.FromArgb(155, 128, 252) : VurguAcik;
                        Color c2 = basili ? Color.FromArgb(72, 42, 190) : uzerinde ? Vurgu : VurguKoyu;
                        using var firca = new LinearGradientBrush(alan, c1, c2, 90f);
                        g.FillPath(firca, yol);
                    }
                    else
                    {
                        using var firca = new SolidBrush(VurguPasif);
                        g.FillPath(firca, yol);
                    }
                    yazi = Color.White;
                    ikonRengi = Color.White;
                    break;

                case ButonStili.Ikincil:
                {
                    Color zemin = !Enabled ? Color.FromArgb(251, 250, 254)
                                : basili ? Lavanta
                                : uzerinde ? LavantaAcik
                                : Kart;
                    Color kenar = Enabled && (uzerinde || basili) ? KesikCizgi : KartKenar;
                    using (var firca = new SolidBrush(zemin)) g.FillPath(firca, yol);
                    using (var kalem = new Pen(kenar)) g.DrawPath(kalem, yol);
                    yazi = Enabled ? MetinKoyu : MetinSoluk;
                    ikonRengi = Enabled ? Vurgu : MetinSoluk;
                    break;
                }

                default: // Hayalet
                    if (Enabled && (uzerinde || basili))
                    {
                        using var firca = new SolidBrush(basili ? Lavanta : LavantaAcik);
                        g.FillPath(firca, yol);
                    }
                    yazi = !Enabled ? MetinSoluk : uzerinde ? Vurgu : MetinOrta;
                    ikonRengi = Enabled ? Vurgu : MetinSoluk;
                    break;
            }
        }

        var metinBoyutu = TextRenderer.MeasureText(g, Text, Font, Size.Empty, TextFormatFlags.NoPadding);
        int ikonAlani = string.IsNullOrEmpty(ikon) ? 0 : P(26);
        int x = (Width - (ikonAlani + metinBoyutu.Width)) / 2;

        if (ikonAlani > 0)
        {
            TextRenderer.DrawText(g, ikon, IkonFontu, new Rectangle(x, 0, P(18), Height), ikonRengi,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        TextRenderer.DrawText(g, Text, Font,
            new Rectangle(x + ikonAlani, 0, metinBoyutu.Width + P(4), Height), yazi,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding |
            TextFormatFlags.SingleLine);
    }
}

/// <summary>Sol menüdeki gezinme butonu.</summary>
internal sealed class NavButon : Control
{
    private static readonly Font IkonFontu = new(IkonFontAdi, 12F);

    private readonly string ikon;
    private bool aktif;
    private bool uzerinde;

    public NavButon(string metin, string ikon)
    {
        this.ikon = ikon;

        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor, true);
        SetStyle(ControlStyles.Selectable, false);

        BackColor = Color.Transparent;
        Font = new Font("Segoe UI Semibold", 9.75F);
        Text = metin;
        Cursor = Cursors.Hand;
        Size = PS(148, 46);
        Margin = PP(0, 0, 0, 6);
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Aktif
    {
        get => aktif;
        set { aktif = value; Invalidate(); }
    }

    protected override void OnMouseEnter(EventArgs e) { uzerinde = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { uzerinde = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var alan = new Rectangle(0, 0, Width - 1, Height - 1);
        if (aktif || uzerinde)
        {
            using var yol = YuvarlakDikdortgen(alan, P(11));
            using var firca = new SolidBrush(aktif ? Color.FromArgb(230, 225, 253) : Color.FromArgb(236, 233, 252));
            g.FillPath(firca, yol);

            if (aktif)
            {
                using var kalem = new Pen(LavantaKoyu);
                g.DrawPath(kalem, yol);
            }
        }

        Color renk = aktif ? Vurgu : MetinOrta;

        TextRenderer.DrawText(g, ikon, IkonFontu, new Rectangle(P(12), 0, P(24), Height), renk,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        TextRenderer.DrawText(g, Text, Font, new Rectangle(P(46), 0, Width - P(50), Height), renk,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding |
            TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
    }
}

/// <summary>Dişli simgeli, renkli noktalı durum rozeti ("MarkItDown hazır" gibi).</summary>
internal sealed class HapEtiket : Control
{
    private static readonly Font IkonFontu = new(IkonFontAdi, 10.5F);
    private Color noktaRengi = Color.Gray;

    public HapEtiket()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor, true);
        SetStyle(ControlStyles.Selectable, false);

        BackColor = Color.Transparent;
        Font = new Font("Segoe UI Semibold", 9F);
        ForeColor = MetinKoyu;
    }

    public void Ayarla(string metin, Color nokta)
    {
        Text = metin;
        noktaRengi = nokta;
        var boyut = TextRenderer.MeasureText(metin, Font, Size.Empty, TextFormatFlags.NoPadding);
        Size = new Size(boyut.Width + P(76), P(40));
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        int golge = P(2);
        var alan = new Rectangle(0, 0, Width - 1, Height - 1 - golge);

        using (var golgeYolu = YuvarlakDikdortgen(new Rectangle(0, golge, Width - 1, Height - 1 - golge), alan.Height / 2))
        using (var golgeFircasi = new SolidBrush(Saydam(Vurgu, 18)))
            g.FillPath(golgeFircasi, golgeYolu);

        using (var yol = YuvarlakDikdortgen(alan, alan.Height / 2))
        using (var zemin = new SolidBrush(Kart))
        using (var kenar = new Pen(KartKenar))
        {
            g.FillPath(zemin, yol);
            g.DrawPath(kenar, yol);
        }

        TextRenderer.DrawText(g, IkonDisli, IkonFontu, new Rectangle(P(12), 0, P(22), alan.Height), MetinOrta,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        TextRenderer.DrawText(g, Text, Font, new Rectangle(P(40), 0, Width - P(66), alan.Height), ForeColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding |
            TextFormatFlags.SingleLine);

        int cap = P(7);
        int halo = P(15);
        int nx = Width - P(22);
        int ny = alan.Height / 2;

        using (var haleFircasi = new SolidBrush(Saydam(noktaRengi, 45)))
            g.FillEllipse(haleFircasi, nx - halo / 2, ny - halo / 2, halo, halo);
        using (var firca = new SolidBrush(noktaRengi))
            g.FillEllipse(firca, nx - cap / 2, ny - cap / 2, cap, cap);
    }
}

/// <summary>İnce, yuvarlak uçlu, degrade ilerleme çubuğu.</summary>
internal sealed class InceIlerleme : Control
{
    private int deger;
    private int maksimum = 1;

    public InceIlerleme()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor, true);
        SetStyle(ControlStyles.Selectable, false);
        BackColor = Color.Transparent;
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Maksimum
    {
        get => maksimum;
        set { maksimum = Math.Max(1, value); deger = Math.Min(deger, maksimum); Invalidate(); }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Deger
    {
        get => deger;
        set { deger = Math.Clamp(value, 0, maksimum); Invalidate(); }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var iz = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var yol = YuvarlakDikdortgen(iz, Height / 2))
        using (var firca = new SolidBrush(Lavanta))
            g.FillPath(firca, yol);

        int doluGenislik = (int)((Width - 1) * (deger / (double)maksimum));
        if (doluGenislik < Height) return;

        var dolu = new Rectangle(0, 0, doluGenislik, Height - 1);
        using (var yol = YuvarlakDikdortgen(dolu, Height / 2))
        using (var firca = new LinearGradientBrush(new Rectangle(0, 0, Math.Max(1, Width), Height), VurguAcik, VurguKoyu, 0f))
            g.FillPath(firca, yol);
    }
}

/// <summary>Açık/kapalı anahtar (toggle switch).</summary>
internal sealed class AnahtarDugme : Control
{
    private bool acik;

    public event EventHandler? Degisti;

    public AnahtarDugme()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor, true);
        SetStyle(ControlStyles.Selectable, false);

        BackColor = Color.Transparent;
        Size = PS(48, 26);
        Cursor = Cursors.Hand;
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Acik
    {
        get => acik;
        set
        {
            if (acik == value) return;
            acik = value;
            Invalidate();
            Degisti?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override void OnClick(EventArgs e)
    {
        Acik = !Acik;
        base.OnClick(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var iz = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var yol = YuvarlakDikdortgen(iz, Height / 2))
        {
            if (acik)
            {
                using var firca = new LinearGradientBrush(iz, VurguAcik, VurguKoyu, 0f);
                g.FillPath(firca, yol);
            }
            else
            {
                using var firca = new SolidBrush(Color.FromArgb(214, 211, 230));
                g.FillPath(firca, yol);
            }
        }

        int bosluk = P(3);
        int cap = Height - bosluk * 2 - 1;
        int x = acik ? Width - cap - bosluk - 1 : bosluk;

        using (var golge = new SolidBrush(Color.FromArgb(40, 30, 27, 58)))
            g.FillEllipse(golge, x, bosluk + 1, cap, cap);
        using (var topuz = new SolidBrush(Color.White))
            g.FillEllipse(topuz, x, bosluk, cap, cap);
    }
}

/// <summary>Kart içinde kullanılan, her satırı elle çizilen liste.</summary>
internal sealed class KartListesi : ListView
{
    public KartListesi()
    {
        View = View.Details;
        OwnerDraw = true;
        FullRowSelect = true;
        MultiSelect = true;
        HideSelection = false;
        ShowItemToolTips = true;
        HeaderStyle = ColumnHeaderStyle.None;
        BorderStyle = BorderStyle.None;
        BackColor = Kart;
        ForeColor = MetinKoyu;
        Dock = DockStyle.Fill;
        DoubleBuffered = true;

        // Satır yüksekliğini belirlemek için 1 px genişliğinde boş bir ImageList
        SmallImageList = new ImageList { ImageSize = new Size(1, P(60)) };
        Columns.Add("", P(600));
    }

    public ListViewItem? HoverOge { get; private set; }

    public void HoverSifirla() => HoverOge = null;

    public void SutunuAyarla()
    {
        if (Columns.Count > 0)
            Columns[0].Width = Math.Max(P(300), ClientSize.Width);
    }

    protected override void OnClientSizeChanged(EventArgs e)
    {
        base.OnClientSizeChanged(e);
        SutunuAyarla();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        var oge = GetItemAt(e.X, e.Y);
        if (ReferenceEquals(oge, HoverOge)) return;

        if (HoverOge?.ListView == this) Invalidate(HoverOge.Bounds);
        HoverOge = oge;
        if (oge is not null) Invalidate(oge.Bounds);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (HoverOge?.ListView == this) Invalidate(HoverOge.Bounds);
        HoverOge = null;
    }

    protected override void OnDrawSubItem(DrawListViewSubItemEventArgs e)
    {
        // Her şey DrawItem içinde çiziliyor
    }
}
