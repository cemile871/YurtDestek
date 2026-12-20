using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using YurtDestek.Core.Enums;

namespace YurtDestek.Desktop;

// Ortak görünüm. İş kuralları ve API istemcilerinden tamamen ayrı.
public class YurtFormu : XtraForm
{
    internal virtual void SayfaYenidenAcildi() { }

    protected override void OnLoad(EventArgs e)
    {
        YurtTema.Uygula(this);
        base.OnLoad(e);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        YurtTema.Uygula(this);
    }
}

internal static class YurtTema
{
    private static bool _koyu;
    private static readonly ConditionalWeakTable<GridView, object> HazirGridler = new();
    private static readonly ConditionalWeakTable<Control, object> HazirKartlar = new();
    private static readonly Font NormalFont = new("Segoe UI", 12f);
    private static readonly Font ButonFont = new("Segoe UI", 11f, FontStyle.Bold);
    private static readonly Font GridFont = new("Segoe UI", 11f);
    private static readonly Font BaslikFont = new("Segoe UI", 11f, FontStyle.Bold);
    private static string TemaDosyasi => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "YurtDestek", "tema.txt");

    internal static bool OtomatikYenile { get; private set; } = true;
    private static string YenileDosyasi => Path.Combine(Path.GetDirectoryName(TemaDosyasi)!, "otomatik-yenile.txt");
    internal static void OtomatikYenileDegistir(bool deger)
    {
        OtomatikYenile = deger;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(YenileDosyasi)!);
            File.WriteAllText(YenileDosyasi, deger ? "evet" : "hayir");
        }
        catch { /* Tercih mevcut oturumda geçerli kalır. */ }
    }

    internal const string Navigasyon = "yd-nav";
    internal const string Kart = "yd-card";
    internal const string AnaButon = "yd-primary";
    internal const string YanButon = "yd-nav-button";
    internal const string Tema = "yd-theme";
    internal const string Soluk = "yd-muted";
    internal const string MaviDeger = "yd-value-blue";
    internal const string YesilDeger = "yd-value-green";
    internal const string TuruncuDeger = "yd-value-amber";
    internal const string KirmiziDeger = "yd-value-red";
    internal const string Tehlike = "yd-danger";

    internal static Color Zemin => _koyu ? Color.FromArgb(17, 25, 39) : Color.FromArgb(241, 245, 250);
    internal static Color Yuzey => _koyu ? Color.FromArgb(30, 42, 60) : Color.White;
    internal static Color Metin => _koyu ? Color.FromArgb(232, 239, 249) : Color.FromArgb(25, 40, 61);
    internal static Color Ikincil => _koyu ? Color.FromArgb(203, 213, 225) : Color.FromArgb(65, 82, 104);
    internal static Color Cizgi => _koyu ? Color.FromArgb(56, 72, 93) : Color.FromArgb(218, 228, 239);
    internal static Color Lacivert => Color.FromArgb(19, 38, 62);
    internal static Color Vurgu => Color.FromArgb(0, 116, 124);
    internal static Color VurguAcik => _koyu ? Color.FromArgb(106, 220, 214) : Color.FromArgb(0, 111, 119);
    internal static Color Mavi => _koyu ? Color.FromArgb(131, 187, 255) : Color.FromArgb(37, 99, 175);
    internal static Color Yesil => _koyu ? Color.FromArgb(120, 218, 174) : Color.FromArgb(25, 125, 83);
    internal static Color Turuncu => _koyu ? Color.FromArgb(255, 196, 111) : Color.FromArgb(162, 89, 0);
    internal static Color Kirmizi => _koyu ? Color.FromArgb(255, 143, 150) : Color.FromArgb(178, 48, 57);

    internal static void Baslat()
    {
        try { _koyu = File.Exists(TemaDosyasi) && File.ReadAllText(TemaDosyasi).Trim() == "koyu"; }
        catch { _koyu = false; }
        try { OtomatikYenile = !File.Exists(YenileDosyasi) || File.ReadAllText(YenileDosyasi).Trim() != "hayir"; }
        catch { OtomatikYenile = true; }
        SkinUygula();
    }

    private static void SkinUygula()
    {
        // DevExpress'in yerleşik açık/koyu görünümleri.
        try
        {
            UserLookAndFeel.Default.SetSkinStyle(_koyu ? "Office 2019 Black" : "Office 2019 Colorful");
        }
        catch { /* Özel renkler yine uygulanır; eksik skin uygulamayı durdurmaz. */ }
    }

    internal static SimpleButton TemaButonu()
    {
        var b = new SimpleButton { Tag = Tema, Text = _koyu ? "Açık tema" : "Koyu tema" };
        b.Click += (_, _) =>
        {
            _koyu = !_koyu;
            SkinUygula();
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(TemaDosyasi)!);
                File.WriteAllText(TemaDosyasi, _koyu ? "koyu" : "acik");
            }
            catch { /* Tercih yazılamasa da mevcut oturumda tema değişir. */ }
            foreach (Form f in Application.OpenForms.Cast<Form>().ToArray())
                if (f is YurtFormu && !f.IsDisposed) Uygula(f);
        };
        return b;
    }

    internal static void Uygula(Form form)
    {
        if (form.IsDisposed || form.Disposing) return;
        form.SuspendLayout();
        try
        {
            form.BackColor = Zemin;
            form.ForeColor = Metin;
            // Sabit pencere boyutları küçük ekranlarda çalışma alanına sığdırılır.
            var alan = Screen.FromControl(form).WorkingArea;
            if (form.TopLevel && form.WindowState == FormWindowState.Normal)
            {
                var boyut = new Size(Math.Min(form.MinimumSize.Width, alan.Width),
                    Math.Min(form.MinimumSize.Height, alan.Height));
                if (form.MinimumSize != boyut) form.MinimumSize = boyut;
                if (form.Width > alan.Width || form.Height > alan.Height)
                    form.Size = new Size(Math.Min(form.Width, alan.Width), Math.Min(form.Height, alan.Height));
            }
            foreach (Control c in form.Controls) Stil(c, false, Zemin);
        }
        finally { form.ResumeLayout(true); }
    }

    private static void Stil(Control c, bool nav, Color arka)
    {
        // Grid ve editörlerin iç, kütüphaneye ait kontrollerini değiştirme.
        if (c is GridControl grid)
        {
            grid.BackColor = Yuzey;
            if (grid.MainView is GridView view) GridStili(view);
            return;
        }
        if (c is SimpleButton b)
        {
            ButonStili(b, nav);
            return;
        }
        if (c is BaseEdit edit)
        {
            Renk(edit.Properties.Appearance, Yuzey, Metin, NormalFont);
            Renk(edit.Properties.AppearanceFocused, Yuzey, Metin, NormalFont);
            Renk(edit.Properties.AppearanceReadOnly, Yuzey, Metin, NormalFont);
            Renk(edit.Properties.AppearanceDisabled, Yuzey, Ikincil, NormalFont);
            return;
        }

        string? tag = c.Tag as string;
        bool navigasyon = nav || tag == Navigasyon;
        if (c is Panel || c is Form)
        {
            if (c is TableLayoutPanel t && t.AutoScroll && t.RowCount > 0 &&
                t.RowStyles.Count == t.RowCount &&
                t.RowStyles.Cast<RowStyle>().All(r => r.SizeType == SizeType.Absolute))
            {
                t.RowCount++;
                t.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            }
            if (tag == Navigasyon) arka = Lacivert;
            else if (tag == Kart) arka = Yuzey;
            c.BackColor = arka;
            if (tag == Kart && !HazirKartlar.TryGetValue(c, out _))
            {
                HazirKartlar.Add(c, new object());
                c.Paint += (_, e) =>
                {
                    if (c.ClientSize.Width < 2 || c.ClientSize.Height < 2) return;
                    using var pen = new Pen(Cizgi);
                    e.Graphics.DrawRectangle(pen, 0, 0, c.ClientSize.Width - 1, c.ClientSize.Height - 1);
                };
            }
        }
        else if (c is System.Windows.Forms.LinkLabel link)
        {
            link.BackColor = arka;
            link.ForeColor = navigasyon ? Color.White : VurguAcik;
            link.LinkColor = navigasyon ? Color.FromArgb(108, 220, 216) : VurguAcik;
            link.ActiveLinkColor = link.LinkColor;
            link.VisitedLinkColor = link.LinkColor;
        }
        else if (c is Label l)
        {
            l.BackColor = arka;
            l.ForeColor = tag switch
            {
                Soluk => navigasyon ? Color.FromArgb(211, 225, 240) : Ikincil,
                MaviDeger => Mavi,
                YesilDeger => Yesil,
                TuruncuDeger => Turuncu,
                KirmiziDeger => Kirmizi,
                _ => navigasyon ? Color.White : Metin
            };
            if (l.Font.Size < 11)
                l.Font = new Font(l.Font.FontFamily, 11, l.Font.Style);
            if (!l.AutoSize) l.TextAlign = ContentAlignment.MiddleLeft;
        }
        else if (c is PictureBox pb)
        {
            pb.BackColor = Yuzey;
            pb.BorderStyle = BorderStyle.FixedSingle;
        }
        else if (c is System.Windows.Forms.ListBox lb)
        {
            lb.BackColor = Yuzey; lb.ForeColor = Metin;
            lb.Font = NormalFont;
            lb.BorderStyle = BorderStyle.FixedSingle;
        }
        else if (c is System.Windows.Forms.ComboBox cb)
        {
            cb.BackColor = Yuzey; cb.ForeColor = Metin;
            cb.Font = NormalFont; cb.FlatStyle = FlatStyle.Flat;
            cb.DrawMode = System.Windows.Forms.DrawMode.OwnerDrawFixed; cb.ItemHeight = Math.Max(cb.ItemHeight, 25);
            if (!HazirKartlar.TryGetValue(cb, out _))
            {
                HazirKartlar.Add(cb, new object());
                cb.DrawItem += (_, e) =>
                {
                    bool secili = (e.State & DrawItemState.Selected) != 0;
                    using var firca = new SolidBrush(secili ? Vurgu : Yuzey);
                    e.Graphics.FillRectangle(firca, e.Bounds);
                    string metin = e.Index >= 0 && e.Index < cb.Items.Count ? (cb.GetItemText(cb.Items[e.Index]) ?? "") : cb.Text;
                    TextRenderer.DrawText(e.Graphics, metin, cb.Font, e.Bounds, secili ? Color.White : Metin, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.Left);
                    e.DrawFocusRectangle();
                };
            }
        }
        else if (c is DateTimePicker dp)
        {
            dp.Font = NormalFont;
            dp.CalendarForeColor = Metin;
            dp.CalendarMonthBackground = Yuzey;
        }
        else if (c is CheckBox ch)
        {
            ch.BackColor = arka;
            ch.ForeColor = navigasyon ? Color.White : Metin;
        }
        else
        {
            c.ForeColor = navigasyon ? Color.White : Metin;
            // Kontrollerin özel çizim ve renk davranışlarına dokunma.
        }

        foreach (Control child in c.Controls)
            Stil(child, navigasyon, arka);
    }

    private static void ButonStili(SimpleButton b, bool nav)
    {
        string? tag = b.Tag as string;
        if (tag == Tema) b.Text = _koyu ? "Açık tema" : "Koyu tema";
        bool ana = tag == AnaButon || (!nav && b.Text is "Giriş yap" or "Arızayı bildir" or "Kaydet"
            or "Değişiklikleri kaydet" or "Hesabı etkinleştir" or "Şifremi değiştir"
            or "İncelemeye al" or "İşleme başla" or "Çözüldü olarak işaretle"
            or "Raporu getir" or "+ Arıza bildir" or "Yeni oda" or "Yeni öğrenci" or "Yeni personel");
        bool zarar = tag == Tehlike || b.Text == "Arızayı sil";
        Color back = zarar ? Color.FromArgb(170, 45, 53)
            : ana ? Vurgu : nav || tag == YanButon ? Color.FromArgb(39, 65, 94) : Yuzey;
        Color fore = ana || zarar || nav || tag == YanButon ? Color.White : Metin;

        b.Appearance.BackColor = back;
        b.Appearance.ForeColor = fore;
        b.Appearance.Font = ButonFont;
        b.Appearance.Options.UseBackColor = true;
        b.Appearance.Options.UseForeColor = true;
        b.Appearance.Options.UseFont = true;
        b.AppearanceHovered.BackColor = ana ? Color.FromArgb(0, 96, 105) :
            nav ? Color.FromArgb(49, 83, 117) : Color.FromArgb(65, 89, 115);
        b.AppearanceHovered.ForeColor = Color.White;
        b.AppearanceHovered.Options.UseBackColor = true;
        b.AppearanceHovered.Options.UseForeColor = true;
        b.LookAndFeel.UseDefaultLookAndFeel = true;
        b.AppearanceDisabled.BackColor = _koyu ? Color.FromArgb(47, 60, 78) : Color.FromArgb(226, 232, 240);
        b.AppearanceDisabled.ForeColor = _koyu ? Color.FromArgb(153, 169, 190) : Color.FromArgb(95, 111, 132);
        b.AppearanceDisabled.Options.UseBackColor = true;
        b.AppearanceDisabled.Options.UseForeColor = true;
        b.Cursor = Cursors.Hand;
    }

    private static void Renk(AppearanceObject ap, Color arka, Color on, Font font)
    {
        ap.BackColor = arka; ap.ForeColor = on; ap.Font = font;
        ap.Options.UseBackColor = ap.Options.UseForeColor = ap.Options.UseFont = true;
    }

    private static void GridStili(GridView view)
    {
        view.RowHeight = 40;
        view.ColumnPanelRowHeight = 42;
        Renk(view.Appearance.Empty, Yuzey, Metin, GridFont);
        Renk(view.Appearance.HeaderPanel, _koyu ? Color.FromArgb(41, 55, 74) : Color.FromArgb(232, 239, 247), Metin, BaslikFont);
        Renk(view.Appearance.FocusedCell, _koyu ? Color.FromArgb(30, 83, 95) : Color.FromArgb(220, 243, 241), Metin, GridFont);
        Renk(view.Appearance.HideSelectionRow, Yuzey, Metin, GridFont);
        view.OptionsFind.FindNullPrompt = "Kayıtlarda ara...";
        view.OptionsFind.FindMode = DevExpress.XtraEditors.FindMode.Always;
        view.OptionsFind.ShowFindButton = false;
        view.OptionsFind.ShowClearButton = false;
        view.Appearance.Row.Font = GridFont;
        view.Appearance.Row.Options.UseFont = true;
        view.Appearance.Row.BackColor = Yuzey;
        view.Appearance.Row.ForeColor = Metin;
        view.Appearance.Row.Options.UseBackColor = true;
        view.Appearance.Row.Options.UseForeColor = true;
        view.OptionsView.EnableAppearanceEvenRow = true;
        view.Appearance.EvenRow.BackColor = _koyu ? Color.FromArgb(35, 49, 67) : Color.FromArgb(247, 250, 253);
        view.Appearance.EvenRow.ForeColor = Metin;
        view.Appearance.EvenRow.Options.UseBackColor = true;
        view.Appearance.EvenRow.Options.UseForeColor = true;
        view.Appearance.HeaderPanel.Font = BaslikFont;
        view.Appearance.HeaderPanel.Options.UseFont = true;
        view.Appearance.HeaderPanel.ForeColor = Metin;
        view.Appearance.HeaderPanel.Options.UseForeColor = true;
        view.Appearance.FocusedRow.BackColor = _koyu ? Color.FromArgb(30, 83, 95) : Color.FromArgb(220, 243, 241);
        view.Appearance.FocusedRow.ForeColor = Metin;
        view.Appearance.FocusedRow.Options.UseBackColor = true;
        view.Appearance.FocusedRow.Options.UseForeColor = true;
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsView.ShowIndicator = false;
        if (!HazirGridler.TryGetValue(view, out _))
        {
            HazirGridler.Add(view, new object());
            view.RowCellStyle += DurumRengi;
        }
    }

    private static void DurumRengi(object sender, RowCellStyleEventArgs e)
    {
        if (e.RowHandle < 0 || sender is not GridView) return;
        if (e.Column.FieldName is "Detay" or "Islem")
        {
            Renk(e.Appearance, _koyu ? Color.FromArgb(27, 66, 82) : Color.FromArgb(224, 244, 243), VurguAcik, BaslikFont);
            return;
        }
        if (e.Column.FieldName is not ("Durum" or "Oncelik" or "EskiDurum" or "YeniDurum")) return;
        var value = Convert.ToString(e.CellValue) ?? "";
        Color? renk = value switch
        {
            "Çözüldü" or "Cozuldu" or "Kapatıldı" or "Kapatildi" => Yesil,
            "Acil" or "İptal edildi" or "IptalEdildi" => Kirmizi,
            "Yüksek" or "Yuksek" or "İnceleniyor" or "Inceleniyor" or "Tekrar açıldı" or "TekrarAcildi" => Turuncu,
            "İşlemde" or "Islemde" or "Personel atandı" or "PersonelAtandi" => VurguAcik,
            "Bildirildi" or "Yeni" => Mavi,
            "Okundu" => Ikincil,
            _ => null
        };
        if (renk.HasValue)
        {
            e.Appearance.ForeColor = renk.Value;
            e.Appearance.Options.UseForeColor = true;
            e.Appearance.Font = BaslikFont;
            e.Appearance.Options.UseFont = true;
        }
    }

    internal static string DurumMetni(ArizaDurumu d) => d switch
    {
        ArizaDurumu.Bildirildi => "Bildirildi",
        ArizaDurumu.Inceleniyor => "İnceleniyor",
        ArizaDurumu.PersonelAtandi => "Personel atandı",
        ArizaDurumu.Islemde => "İşlemde",
        ArizaDurumu.Cozuldu => "Çözüldü",
        ArizaDurumu.Kapatildi => "Kapatıldı",
        ArizaDurumu.TekrarAcildi => "Tekrar açıldı",
        ArizaDurumu.IptalEdildi => "İptal edildi",
        _ => d.ToString()
    };

    internal static string OncelikMetni(Oncelik o) => o switch
    {
        Oncelik.Dusuk => "Düşük", Oncelik.Yuksek => "Yüksek",
        Oncelik.Acil => "Acil", _ => "Normal"
    };

    internal static Panel OzetKart(string baslik, Label deger, Color renk)
    {
        var panel = new Panel
        {
            Tag = Kart,
            Dock = DockStyle.Fill, Padding = new Padding(17, 12, 17, 12),
            Margin = new Padding(5)
        };
        var etiket = new Label
        {
            Tag = Soluk, Text = baslik, Dock = DockStyle.Top, Height = 28,
            Font = new Font("Segoe UI", 12f)
        };
        deger.Text = "—";
        deger.Tag = renk == Color.SeaGreen ? YesilDeger :
            renk == Color.DarkOrange ? TuruncuDeger :
            renk == Color.Firebrick ? KirmiziDeger : MaviDeger;
        deger.Dock = DockStyle.Fill;
        deger.Font = new Font("Segoe UI", 24, FontStyle.Bold);
        panel.Controls.Add(deger);
        panel.Controls.Add(etiket);
        return panel;
    }

    internal static Label Baslik(string metin, float boyut = 21, bool soluk = false)
    {
        return new Label { Text = metin, Tag = soluk ? Soluk : null,
            Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", boyut, soluk ? FontStyle.Regular : FontStyle.Bold) };
    }
}
