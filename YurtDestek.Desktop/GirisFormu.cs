using DevExpress.XtraEditors;
using System.Drawing;
using System.Net.Http;
using System.Windows.Forms;

namespace YurtDestek.Desktop;

public class GirisFormu : XtraForm
{
    private readonly TextEdit txtKullanici = new();
    private readonly TextEdit txtSifre = new();
    private readonly SimpleButton btnGiris = new();

    public OturumBilgisi? Oturum { get; private set; }

    public GirisFormu()
    {
        Text = "YurtDestek | Giriş";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(900, 560);
        MinimumSize = new Size(820, 540);
        Font = new Font("Segoe UI", 11);
        BackColor = Color.White;

        var ana = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0)
        };

        ana.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 40));

        ana.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 60));

        ana.RowStyles.Add(
            new RowStyle(SizeType.Percent, 100));

        Controls.Add(ana);

        var sol = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(20, 46, 70),
            Margin = new Padding(0)
        };

        var marka = new Label
        {
            Text = "YurtDestek",
            Font = new Font("Segoe UI", 29, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(30, 175)
        };

        var alt = new Label
        {
            Text = "Arıza bildirim ve takip sistemi",
            Font = new Font("Segoe UI", 12),
            ForeColor = Color.LightBlue,
            AutoSize = true,
            Location = new Point(32, 235)
        };

        sol.Controls.Add(marka);
        sol.Controls.Add(alt);

        ana.Controls.Add(sol, 0, 0);

        var form = new TableLayoutPanel
        {
            Width = 330,
            Height = 420,
            ColumnCount = 1,
            RowCount = 9,
            Anchor = AnchorStyles.None,
            BackColor = Color.White
        };

        int[] yukseklikler =
            { 60, 40, 30, 48, 30, 48, 40, 60, 45 };

        foreach (int yukseklik in yukseklikler)
            form.RowStyles.Add(
                new RowStyle(SizeType.Absolute, yukseklik));

        ana.Controls.Add(form, 1, 0);

        form.Controls.Add(Etiket(
            "Hoş geldiniz", 26, true), 0, 0);

        form.Controls.Add(Etiket(
            "Hesabınıza giriş yapın.", 11), 0, 1);

        form.Controls.Add(Etiket(
            "Kullanıcı adı / Öğrenci numarası", 10), 0, 2);

        txtKullanici.Dock = DockStyle.Fill;
        txtKullanici.Properties.AutoHeight = false;
        txtKullanici.Properties.Appearance.Font =
            new Font("Segoe UI", 12);

        form.Controls.Add(txtKullanici, 0, 3);

        form.Controls.Add(Etiket("Şifre", 10), 0, 4);

        txtSifre.Dock = DockStyle.Fill;
        txtSifre.Properties.AutoHeight = false;
        txtSifre.Properties.UseSystemPasswordChar = true;
        txtSifre.Properties.Appearance.Font =
            new Font("Segoe UI", 12);

        form.Controls.Add(txtSifre, 0, 5);

        var sifreGoster = new CheckBox
        {
            Text = "Şifreyi göster",
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 10)
        };

        sifreGoster.CheckedChanged += (_, _) =>
            txtSifre.Properties.UseSystemPasswordChar =
                !sifreGoster.Checked;

        form.Controls.Add(sifreGoster, 0, 6);

        btnGiris.Text = "Giriş yap";
        btnGiris.Dock = DockStyle.Fill;

        btnGiris.Appearance.Font =
            new Font("Segoe UI", 12, FontStyle.Bold);

        btnGiris.Appearance.Options.UseFont = true;

        btnGiris.Click += async (_, _) => await GirisAsync();

        form.Controls.Add(btnGiris, 0, 7);
        var linkler = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            WrapContents = false
        };

        var etkinlestir = new System.Windows.Forms.LinkLabel
        {
            Text = "Hesabımı etkinleştir",
            AutoSize = true,
            Font = new Font("Segoe UI", 10),
            Margin = new Padding(3, 10, 10, 0)
        };

        etkinlestir.LinkClicked += (_, _) =>
        {
            using var pencere = new HesapKurtarmaFormu(
                true, txtKullanici.Text.Trim());

            pencere.ShowDialog(this);
        };

        var sifremiUnuttum = new System.Windows.Forms.LinkLabel
        {
            Text = "Şifremi unuttum",
            AutoSize = true,
            Font = new Font("Segoe UI", 10),
            Margin = new Padding(3, 10, 3, 0)
        };

        sifremiUnuttum.LinkClicked += (_, _) =>
        {
            using var pencere = new HesapKurtarmaFormu(
                false, txtKullanici.Text.Trim());

            pencere.ShowDialog(this);
        };

        linkler.Controls.Add(etkinlestir);
        linkler.Controls.Add(sifremiUnuttum);

        form.Controls.Add(linkler, 0, 8);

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