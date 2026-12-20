using DevExpress.XtraEditors;
using System.Drawing;
using System.Net.Http;
using System.Windows.Forms;

namespace YurtDestek.Desktop;

public class GirisFormu : YurtFormu
{
    private readonly TextEdit txtKullanici = new();
    private readonly TextEdit txtSifre = new();
    private readonly SimpleButton btnGiris = new();

    public OturumBilgisi? Oturum { get; private set; }

    public GirisFormu()
    {
        Text = "YurtDestek | Giriş";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(980, 620);
        MinimumSize = new Size(830, 560);

        var ana = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1,
            Margin = new Padding(0)
        };
        ana.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 39));
        ana.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 61));
        ana.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(ana);

        var markaPaneli = new TableLayoutPanel
        {
            Tag = YurtTema.Navigasyon, Dock = DockStyle.Fill,
            ColumnCount = 1, RowCount = 4, Margin = new Padding(0),
            Padding = new Padding(30)
        };
        markaPaneli.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
        markaPaneli.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
        markaPaneli.RowStyles.Add(new RowStyle(SizeType.Absolute, 75));
        markaPaneli.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
        markaPaneli.Controls.Add(YurtTema.Baslik("YurtDestek", 31), 0, 1);
        markaPaneli.Controls.Add(YurtTema.Baslik("Yurt arızaları için bildirim ve takip sistemi", 13, true), 0, 2);
        ana.Controls.Add(markaPaneli, 0, 0);

        var sag = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
            Margin = new Padding(0), Padding = new Padding(18)
        };
        sag.RowStyles.Add(new RowStyle(SizeType.Absolute, 45));
        sag.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var tema = YurtTema.TemaButonu();
        tema.Size = new Size(110, 35);
        tema.Anchor = AnchorStyles.Right;
        sag.Controls.Add(tema, 0, 0);

        var form = new TableLayoutPanel
        {
            Tag = YurtTema.Kart, Width = 418, Height = 450,
            ColumnCount = 1, RowCount = 10, Anchor = AnchorStyles.None,
            Padding = new Padding(24, 15, 24, 15)
        };
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        int[] yukseklikler = { 47, 29, 26, 46, 26, 46, 37, 53, 47, 18 };
        foreach (var h in yukseklikler) form.RowStyles.Add(new RowStyle(SizeType.Absolute, h));
        form.Controls.Add(YurtTema.Baslik("Hoş geldiniz", 24), 0, 0);
        form.Controls.Add(YurtTema.Baslik("Hesabınıza giriş yapın.", 11, true), 0, 1);
        form.Controls.Add(Etiket("Kullanıcı adı / Öğrenci numarası", 10, true), 0, 2);
        txtKullanici.Dock = DockStyle.Fill;
        txtKullanici.Properties.AutoHeight = false;
        form.Controls.Add(txtKullanici, 0, 3);
        form.Controls.Add(Etiket("Şifre", 10, true), 0, 4);
        txtSifre.Dock = DockStyle.Fill;
        txtSifre.Properties.AutoHeight = false;
        txtSifre.Properties.UseSystemPasswordChar = true;
        form.Controls.Add(txtSifre, 0, 5);

        var sifreGoster = new CheckBox { Text = "Şifreyi göster", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10) };
        sifreGoster.CheckedChanged += (_, _) => txtSifre.Properties.UseSystemPasswordChar = !sifreGoster.Checked;
        form.Controls.Add(sifreGoster, 0, 6);
        btnGiris.Text = "Giriş yap";
        btnGiris.Tag = YurtTema.AnaButon;
        btnGiris.Dock = DockStyle.Fill;
        btnGiris.Click += async (_, _) => await GirisAsync();
        form.Controls.Add(btnGiris, 0, 7);

        var linkler = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true };
        var etkinlestir = new System.Windows.Forms.LinkLabel { Text = "Hesabımı etkinleştir", AutoSize = true, Font = new Font("Segoe UI", 10), Margin = new Padding(3, 10, 14, 0) };
        etkinlestir.LinkClicked += (_, _) =>
        {
            using var pencere = new HesapKurtarmaFormu(true, txtKullanici.Text.Trim());
            pencere.ShowDialog(this);
        };
        var sifremiUnuttum = new System.Windows.Forms.LinkLabel { Text = "Şifremi unuttum", AutoSize = true, Font = new Font("Segoe UI", 10), Margin = new Padding(3, 10, 3, 0) };
        sifremiUnuttum.LinkClicked += (_, _) =>
        {
            using var pencere = new HesapKurtarmaFormu(false, txtKullanici.Text.Trim());
            pencere.ShowDialog(this);
        };
        linkler.Controls.Add(etkinlestir);
        linkler.Controls.Add(sifremiUnuttum);
        form.Controls.Add(linkler, 0, 8);
        sag.Controls.Add(form, 0, 1);
        ana.Controls.Add(sag, 1, 0);
        AcceptButton = btnGiris;
    }

    private static Label Etiket(
        string metin, float boyut, bool kalin = false)
    {
        return new Label
        {
            Text = metin,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.FromArgb(20, 46, 70),
            Font = new Font("Segoe UI", boyut,
                kalin ? FontStyle.Bold : FontStyle.Regular)
        };
    }

    private async Task GirisAsync()
    {
        if (string.IsNullOrWhiteSpace(txtKullanici.Text) ||
            string.IsNullOrWhiteSpace(txtSifre.Text))
        {
            XtraMessageBox.Show(
                "Lütfen kullanıcı adınızı ve şifrenizi girin.");

            return;
        }

        btnGiris.Enabled = false;
        btnGiris.Text = "Giriş yapılıyor...";

        try
        {
            var sonuc = await ApiClient.GirisYapAsync(
                txtKullanici.Text.Trim(),
                txtSifre.Text);

            if (sonuc == null || !sonuc.Basarili)
            {
                XtraMessageBox.Show(
                    "Kullanıcı adı veya şifre hatalı.");

                return;
            }

            if (string.IsNullOrWhiteSpace(sonuc.Token) ||
                sonuc.Rol is not ("Ogrenci" or "Yonetici"))
            {
                XtraMessageBox.Show("Geçersiz oturum bilgisi.");
                return;
            }

            Oturum = sonuc;
            DialogResult = DialogResult.OK;
        }
        catch (HttpRequestException)
        {
            XtraMessageBox.Show(
                "Sunucuya bağlanılamadı. API'nin açık olduğunu kontrol edin.");
        }
        catch (TaskCanceledException)
        {
            XtraMessageBox.Show("Bağlantı zaman aşımına uğradı.");
        }
        catch (InvalidOperationException ex)
        {
            XtraMessageBox.Show(ex.Message);
        }
        finally
        {
            txtSifre.Text = "";
            btnGiris.Enabled = true;
            btnGiris.Text = "Giriş yap";
        }
    }
}
