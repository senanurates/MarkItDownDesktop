using System.Drawing;
using System.Windows.Forms;
using static MarkItDownDesktop.Tema;

namespace MarkItDownDesktop;

/// <summary>Dönüştürülen Markdown'ı gösteren, kopyalama ve kaydetme imkânı veren pencere.</summary>
internal sealed class OnizlemeForm : Form
{
    public OnizlemeForm(DosyaKaydi kayit, Func<DosyaKaydi, IWin32Window, bool> kaydet)
    {
        SuspendLayout();
        AutoScaleMode = AutoScaleMode.None;
        Text = $"Önizleme · {kayit.MdAdi}";
        Font = new Font("Segoe UI", 9.75F);
        BackColor = IcerikZemin;
        ForeColor = MetinKoyu;
        StartPosition = FormStartPosition.CenterParent;
        Size = PS(920, 720);
        MinimumSize = PS(560, 420);
        ShowInTaskbar = false;
        ShowIcon = false;
        KeyPreview = true;

        var duzen = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = PP(26, 22, 26, 22),
            BackColor = IcerikZemin
        };
        duzen.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        duzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        duzen.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        duzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Controls.Add(duzen);

        // ---------- Başlık ----------
        var baslik = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            Dock = DockStyle.Fill,
            BackColor = IcerikZemin,
            Margin = PP(0, 0, 0, 16)
        };
        baslik.Controls.Add(new Label
        {
            Text = kayit.MdAdi,
            Font = new Font("Segoe UI", 15F, FontStyle.Bold),
            ForeColor = MetinKoyu,
            AutoSize = true,
            Margin = Padding.Empty
        });
        baslik.Controls.Add(new Label
        {
            Text = $"{kayit.KarakterSayisi:N0} karakter   ·   ≈ {kayit.TahminiToken:N0} token   ·   kaynak: {Path.GetFileName(kayit.Kaynak)}",
            ForeColor = MetinGri,
            AutoSize = true,
            Margin = PP(1, 3, 0, 0)
        });
        duzen.Controls.Add(baslik, 0, 0);

        // ---------- Metin alanı ----------
        var kart = new KartPanel
        {
            Dock = DockStyle.Fill,
            Padding = PP(18, 16, 8, 18),
            Margin = PP(0, 0, 0, 18)
        };
        var metin = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            WordWrap = true,
            ScrollBars = ScrollBars.Vertical,
            BorderStyle = BorderStyle.None,
            BackColor = Kart,
            ForeColor = MetinKoyu,
            Font = new Font("Consolas", 10.5F),
            MaxLength = 0,
            Text = (kayit.Markdown ?? "").ReplaceLineEndings("\r\n")
        };
        kart.Controls.Add(metin);
        duzen.Controls.Add(kart, 0, 1);

        // ---------- Alt çubuk ----------
        var alt = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = IcerikZemin,
            Margin = Padding.Empty
        };
        alt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        alt.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var bilgi = new Label
        {
            Text = "Esc ile kapat",
            ForeColor = MetinSoluk,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = Padding.Empty
        };

        var butonlar = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = false,
            Anchor = AnchorStyles.Right,
            BackColor = IcerikZemin,
            Margin = Padding.Empty
        };
        var btnKapat = new ModernButon("Kapat", "", ButonStili.Hayalet);
        var btnKopyala = new ModernButon("Kopyala", IkonKopyala, ButonStili.Ikincil);
        var btnKaydet = new ModernButon("Kaydet…", IkonIndir, ButonStili.Birincil) { Margin = Padding.Empty };
        butonlar.Controls.Add(btnKapat);
        butonlar.Controls.Add(btnKopyala);
        butonlar.Controls.Add(btnKaydet);

        alt.Controls.Add(bilgi, 0, 0);
        alt.Controls.Add(butonlar, 1, 0);
        duzen.Controls.Add(alt, 0, 2);

        // ---------- Olaylar ----------
        btnKapat.Click += (_, _) => Close();

        btnKopyala.Click += (_, _) =>
        {
            if (string.IsNullOrEmpty(kayit.Markdown)) return;
            try
            {
                Clipboard.SetText(kayit.Markdown);
                bilgi.ForeColor = Yesil;
                bilgi.Text = "✓ Panoya kopyalandı";
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Kopyalanamadı", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        };

        btnKaydet.Click += (_, _) =>
        {
            if (kaydet(kayit, this))
            {
                bilgi.ForeColor = Mavi;
                bilgi.Text = "✓ Kaydedildi → " + kayit.KaydedilenYol;
            }
        };

        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape)
            {
                Close();
                e.Handled = true;
            }
        };

        Shown += (_, _) => metin.Select(0, 0);

        ResumeLayout(false);
        PerformLayout();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        BaslikCubugunuBoya(Handle, IcerikZemin);
    }
}
