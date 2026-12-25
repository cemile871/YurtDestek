using DevExpress.XtraEditors;
using System.Drawing;
using System.Windows.Forms;

namespace YurtDestek.Desktop;

public class HesapKurtarmaFormu : YurtFormu
{
    private readonly bool _etkinlestirme;

    private readonly TextEdit _numara = new();
    private readonly TextEdit _kod = new();
    private readonly TextEdit _sifre = new();
    private readonly TextEdit _tekrar = new();

    private readonly TableLayoutPanel _govde = new();

    public HesapKurtarmaFormu(
        bool etkinlestirme, string kullaniciAdi = "")
    {
        _etkinlestirme = etkinlestirme;

        string baslik = etkinlestirme
            ? "Hesabımı etkinleştir"
            : "Şifremi unuttum";

        Text = "YurtDestek | " + baslik;
        ClientSize = new Size(586, 680);
        MinimumSize = new Size(460, 460);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.White;

        _govde.Dock = DockStyle.Fill;
        _govde.ColumnCount = 1;
        _govde.Padding = new Padding(25);
        _govde.AutoScroll = true;

        var ustBaslik = new Label
        {
            Text = baslik,
            Font = new Font("Segoe UI", 21, FontStyle.Bold),
            ForeColor = Color.FromArgb(20, 46, 70)
        };

        SatirEkle(ustBaslik, 56);
        SatirEkle(new Label{Text="Kod kayıtlı telefona gönderilir. Sunum hesabı için giriş ekranında kurulumda belirlediğiniz şifreyi kullanın.",Tag="ipucu",Padding=new Padding(8,0,8,0)},72);

        _numara.Text = kullaniciAdi;

        AlanEkle("Öğrenci numarası", _numara);

        var kodButonu = new YdButon
        {
            Text = "Doğrulama kodu iste"
        };

        kodButonu.Click += async (_, _) =>
            await CalistirAsync(KodIsteAsync);

        SatirEkle(kodButonu, 50);

        _kod.Properties.MaxLength = 6;

        AlanEkle("6 haneli doğrulama kodu", _kod);

        _sifre.Properties.UseSystemPasswordChar = true;
        _sifre.Properties.MaxLength = 128;

        AlanEkle("Yeni şifre", _sifre);

        _tekrar.Properties.UseSystemPasswordChar = true;
        _tekrar.Properties.MaxLength = 128;

        AlanEkle("Yeni şifre tekrar", _tekrar);

        var kaydet = new YdButon
        {
            Text = etkinlestirme
                ? "Hesabı etkinleştir"
                : "Şifremi değiştir"
        };

        kaydet.Click += async (_, _) =>
            await CalistirAsync(SifreBelirleAsync);

        SatirEkle(kaydet, 55);

        Controls.Add(_govde);
    }

    private void SatirEkle(Control kontrol, int yukseklik)
    {
        int satir = _govde.RowCount++;

        _govde.RowStyles.Add(
            new RowStyle(SizeType.Absolute, yukseklik));

        kontrol.Dock = DockStyle.Fill;

        _govde.Controls.Add(kontrol, 0, satir);
    }

    private void AlanEkle(string baslik, TextEdit alan)
    {
        SatirEkle(new Label
        {
            Text = baslik,
            Font = new Font("Segoe UI", 11)
        }, 28);

        alan.Properties.AutoHeight = false;

        SatirEkle(alan, 40);
    }

    private async Task CalistirAsync(Func<Task> islem)
    {
        _govde.Enabled = false;

        try
        {
            await islem();
        }
        catch
        {
            XtraMessageBox.Show(
                "İşlem gerçekleştirilemedi. Bağlantınızı kontrol edin.");
        }
        finally
        {
            if (!IsDisposed)
                _govde.Enabled = true;
        }
    }

    private async Task KodIsteAsync()
    {
        if (string.IsNullOrWhiteSpace(_numara.Text))
        {
            XtraMessageBox.Show("Öğrenci numaranızı girin.");
            return;
        }

        var cevap = await HesapKurtarmaApiClient
            .KodIsteAsync(
                _numara.Text.Trim(),
                _etkinlestirme);

        XtraMessageBox.Show(cevap.Mesaj);
    }

    private async Task SifreBelirleAsync()
    {
        if (string.IsNullOrWhiteSpace(_numara.Text))
        {
            XtraMessageBox.Show("Öğrenci numaranızı girin.");
            return;
        }

        if (_kod.Text.Length != 6 ||
            !_kod.Text.All(char.IsAsciiDigit))
        {
            XtraMessageBox.Show(
                "6 haneli doğrulama kodunu girin.");

            return;
        }

        if (_sifre.Text.Length < 12 ||
            _sifre.Text.Length > 128)
        {
            XtraMessageBox.Show(
                "Şifre 12 ile 128 karakter arasında olmalıdır.");

            return;
        }

        if (_sifre.Text != _tekrar.Text)
        {
            XtraMessageBox.Show("Şifreler eşleşmiyor.");
            return;
        }

        var cevap = await HesapKurtarmaApiClient
            .SifreBelirleAsync(
                _numara.Text.Trim(),
                _kod.Text,
                _sifre.Text,
                _etkinlestirme);

        _sifre.Text = "";
        _tekrar.Text = "";

        XtraMessageBox.Show(cevap.Mesaj);

        if (cevap.Basarili)
            DialogResult = DialogResult.OK;
    }
}
