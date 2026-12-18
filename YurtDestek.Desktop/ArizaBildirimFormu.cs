using DevExpress.XtraEditors;
using System.Drawing;
using System.Windows.Forms;
using System.IO;

namespace YurtDestek.Desktop;

public class ArizaBildirimFormu : XtraForm
{
    private readonly OturumBilgisi _oturum;

    private readonly TextEdit _baslik = new();
    private readonly MemoEdit _aciklama = new();
    private readonly System.Windows.Forms.ComboBox _kategori = new();
    private readonly System.Windows.Forms.ComboBox _oncelik = new();
    private readonly SimpleButton _oneri = new();
    private readonly SimpleButton _kaydet = new();
    private readonly Label _sonuc = new();
    private readonly List<string> _fotografYollari = new();
    private readonly SimpleButton _fotoSec = new();

    public ArizaBildirimFormu(OturumBilgisi oturum)
    {
        _oturum = oturum;

        Text = "YurtDestek | Yeni arıza bildir";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(620, 650);
        MinimumSize = new Size(580, 620);
        BackColor = Color.White;

        var form = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 12,
            Padding = new Padding(25),
            AutoScroll = true
        };

        int[] satirlar =
        {
            50, 26, 42, 26, 115, 26,
            38, 26, 38, 48, 75, 55
        };

        foreach (int yukseklik in satirlar)
            form.RowStyles.Add(
                new RowStyle(SizeType.Absolute, yukseklik));

        form.Controls.Add(Etiket("Yeni arıza bildir", 23), 0, 0);
        form.Controls.Add(Etiket("Arıza başlığı"), 0, 1);

        _baslik.Dock = DockStyle.Fill;
        _baslik.Properties.AutoHeight = false;
        _baslik.Properties.MaxLength = 200;
        form.Controls.Add(_baslik, 0, 2);

        form.Controls.Add(Etiket("Açıklama"), 0, 3);

        _aciklama.Dock = DockStyle.Fill;
        _aciklama.Properties.MaxLength = 4000;
        form.Controls.Add(_aciklama, 0, 4);

        form.Controls.Add(Etiket("Kategori"), 0, 5);

        _kategori.Dock = DockStyle.Fill;
        _kategori.DropDownStyle = ComboBoxStyle.DropDownList;
        form.Controls.Add(_kategori, 0, 6);

        form.Controls.Add(Etiket("Öncelik"), 0, 7);

        _oncelik.Dock = DockStyle.Fill;
        _oncelik.DropDownStyle = ComboBoxStyle.DropDownList;

        _oncelik.Items.AddRange(
            new object[] { "Düşük", "Normal", "Yüksek", "Acil" });

        _oncelik.SelectedIndex = 1;
        form.Controls.Add(_oncelik, 0, 8);

        _oneri.Text = "Yapay zekâ önerisi al";
        _oneri.Dock = DockStyle.Fill;
        _oneri.Enabled = false;

        _oneri.Click += async (_, _) =>
            await OneriAlAsync();

        var islemler = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            WrapContents = false
        };

        _oneri.Dock = DockStyle.None;
        _oneri.Size = new Size(190, 38);

        _fotoSec.Text = "Fotoğraf ekle";
        _fotoSec.Size = new Size(160, 38);

        _fotoSec.Click += (_, _) => FotografSec();

        var fotoTemizle = new SimpleButton
        {
            Text = "Temizle",
            Size = new Size(80, 38)
        };

        fotoTemizle.Click += (_, _) =>
        {
            _fotografYollari.Clear();
            _fotoSec.Text = "Fotoğraf ekle";
        };

        islemler.Controls.Add(_oneri);
        islemler.Controls.Add(_fotoSec);
        islemler.Controls.Add(fotoTemizle);

        form.Controls.Add(islemler, 0, 9);

        _sonuc.Text = "Kategori ve öncelik önerisi burada gösterilecek.";
        _sonuc.Dock = DockStyle.Fill;
        _sonuc.ForeColor = Color.FromArgb(20, 125, 133);
        _sonuc.Padding = new Padding(5);
        _sonuc.Font = new Font("Segoe UI", 10);
        form.Controls.Add(_sonuc, 0, 10);

        var butonlar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft
        };

        _kaydet.Text = "Arızayı bildir";
        _kaydet.Size = new Size(160, 40);
        _kaydet.Enabled = false;

        _kaydet.Click += async (_, _) =>
            await KaydetAsync();

        var vazgec = new SimpleButton
        {
            Text = "Vazgeç",
            Size = new Size(100, 40),
            DialogResult = DialogResult.Cancel
        };

        butonlar.Controls.Add(_kaydet);
        butonlar.Controls.Add(vazgec);

        form.Controls.Add(butonlar, 0, 11);
        Controls.Add(form);

        Shown += async (_, _) => await KategorileriYukleAsync();
    }

    private static Label Etiket(string metin, int boyut = 11)
    {
        return new Label
        {
            Text = metin,
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", boyut, FontStyle.Bold),
            ForeColor = Color.FromArgb(20, 46, 70)
        };
    }

    private async Task KategorileriYukleAsync()
    {
        try
        {
            var kategoriler = await ArizaBildirimApiClient
                .KategorilerAsync(_oturum);

            _kategori.DisplayMember = "Ad";
            _kategori.ValueMember = "Id";
            _kategori.DataSource = kategoriler;
            _kategori.SelectedIndex = -1;

            _kaydet.Enabled = kategoriler.Count > 0;
            _oneri.Enabled = kategoriler.Count > 0;
        }
        catch
        {
            XtraMessageBox.Show("Kategoriler yüklenemedi.");
        }
    }

    private bool MetinGecerliMi()
    {
        if (string.IsNullOrWhiteSpace(_baslik.Text) ||
            string.IsNullOrWhiteSpace(_aciklama.Text))
        {
            XtraMessageBox.Show(
                "Başlık ve açıklama alanlarını doldurun.");

            return false;
        }

        return true;
    }
    private async Task OneriAlAsync()
    {
        if (!MetinGecerliMi())
            return;

        string baslik = _baslik.Text.Trim();
        string aciklama = _aciklama.Text.Trim();

        _oneri.Enabled = false;
        _kaydet.Enabled = false;
        _sonuc.Text = "Öneriler hazırlanıyor...";

        try
        {
            var kategoriGorevi = ArizaBildirimApiClient
                .KategoriTahminAsync(_oturum, baslik, aciklama);

            var oncelikGorevi = ArizaBildirimApiClient
                .OncelikTahminAsync(_oturum, baslik, aciklama);

            await Task.WhenAll(kategoriGorevi, oncelikGorevi);

            var kategori = await kategoriGorevi;
            var oncelik = await oncelikGorevi;

            if (_baslik.Text.Trim() != baslik ||
                _aciklama.Text.Trim() != aciklama)
            {
                _sonuc.Text = "Açıklama değişti. Tekrar öneri alın.";
                return;
            }

            if (kategori.OneriVar &&
                kategori.KategoriId.HasValue)
            {
                _kategori.SelectedValue =
                    kategori.KategoriId.Value;
            }

            if (oncelik.OncelikId is >= 1 and <= 4)
                _oncelik.SelectedIndex = oncelik.OncelikId - 1;

            _sonuc.Text =
                $"Kategori: {kategori.Kategori ?? "Öneri yok"}\n" +
                $"Öncelik: {_oncelik.Text}\n" +
                oncelik.Gerekce;
        }
        catch
        {
            _sonuc.Text =
                "Öneri alınamadı. Elle seçim yapabilirsiniz.";
        }
        finally
        {
            _oneri.Enabled = true;
            _kaydet.Enabled = true;
        }
    }
    private async Task<bool> BenzerArizaKontrolAsync(
    string baslik, string aciklama)
    {
        try
        {
            var arizalar = await ArizaBildirimApiClient
                .BenzerArizalariGetirAsync(
                    _oturum, baslik, aciklama);

            if (arizalar.Count == 0)
                return true;

            string liste = string.Join(
                Environment.NewLine,
                arizalar.Select(x =>
                    $"#{x.ArizaId} - {x.Baslik}"));

            var cevap = XtraMessageBox.Show(
                "Daha önce bildirdiğiniz benzer arızalar bulundu:\n\n" +
                liste +
                "\n\nYine de yeni arıza oluşturmak ister misiniz?",
                "Benzer arıza bulundu",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            return cevap == DialogResult.Yes;
        }
        catch
        {
            var cevap = XtraMessageBox.Show(
                "Benzer arıza kontrolü yapılamadı.\n" +
                "Arızayı yine de bildirmek ister misiniz?",
                "Benzer arıza kontrolü",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            return cevap == DialogResult.Yes;
        }
    }
    private async Task KaydetAsync()
    {
        if (!MetinGecerliMi())
            return;

        if (_kategori.SelectedItem is not KategoriSecenek kategori)
        {
            XtraMessageBox.Show("Lütfen kategori seçin.");
            return;
        }

        _kaydet.Enabled = false;
        _oneri.Enabled = false;
        _fotoSec.Enabled = false;

        var secilenFotograflar = _fotografYollari.ToArray();

        try
        {
            string baslik = _baslik.Text.Trim();
            string aciklama = _aciklama.Text.Trim();
            int oncelik = _oncelik.SelectedIndex + 1;

            if (!await BenzerArizaKontrolAsync(baslik, aciklama))
                return;

            var sonuc = await ArizaBildirimApiClient.KaydetAsync(
                _oturum,
                baslik,
                aciklama,
                kategori.Id,
                oncelik);

            if (!sonuc.Basarili)
            {
                XtraMessageBox.Show(sonuc.Mesaj);
                return;
            }

            int yuklenen = 0;

            if (sonuc.ArizaId.HasValue)
            {
                foreach (string dosya in secilenFotograflar)
                {
                    try
                    {
                        var fotografSonucu =
                            await FotografApiClient.YukleAsync(
                                _oturum,
                                sonuc.ArizaId.Value,
                                dosya);

                        if (fotografSonucu.Basarili)
                            yuklenen++;
                    }
                    catch
                    {
                        // Arıza kaydı korunur.
                    }
                }
            }

            string mesaj = sonuc.Mesaj;

            if (secilenFotograflar.Length > 0)
            {
                mesaj += $"\n\n{yuklenen}/{secilenFotograflar.Length} fotoğraf yüklendi.";

                if (yuklenen < secilenFotograflar.Length)
                    mesaj += "\nBazı fotoğraflar yüklenemedi.";
            }

            XtraMessageBox.Show(mesaj);

            DialogResult = DialogResult.OK;
        }
        catch
        {
            XtraMessageBox.Show(
                "Arıza kaydedilemedi. Bağlantınızı kontrol edin.");
        }
        finally
        {
            _kaydet.Enabled = true;
            _oneri.Enabled = true;
            _fotoSec.Enabled = true;
        }
    }

    private void FotografSec()
    {
        using var pencere = new System.Windows.Forms.OpenFileDialog
        {
            Title = "Arıza fotoğraflarını seçin",
            Filter = "Görseller|*.jpg;*.jpeg;*.png",
            Multiselect = true,
            CheckFileExists = true
        };

        if (pencere.ShowDialog(this) != DialogResult.OK)
            return;

        if (pencere.FileNames.Length > 5)
        {
            XtraMessageBox.Show(
                "En fazla 5 fotoğraf seçebilirsiniz.");

            return;
        }

        foreach (string dosya in pencere.FileNames)
        {
            var bilgi = new FileInfo(dosya);

            if (bilgi.Length > 5 * 1024 * 1024)
            {
                XtraMessageBox.Show(
                    "Her fotoğraf en fazla 5 MB olabilir.");

                return;
            }
        }

        _fotografYollari.Clear();
        _fotografYollari.AddRange(pencere.FileNames);

        _fotoSec.Text =
            $"{_fotografYollari.Count} fotoğraf seçildi";
    }
}