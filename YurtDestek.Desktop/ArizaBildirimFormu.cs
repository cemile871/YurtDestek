using DevExpress.XtraEditors;
using System.Drawing;
using System.Windows.Forms;
using System.IO;

namespace YurtDestek.Desktop;

public class ArizaBildirimFormu : YurtFormu
{
    private readonly OturumBilgisi _oturum;
    internal event Action<object?, bool>? SayfaTamamlandi;
    private bool _kaydediliyor, _oneriBekliyor;

    private readonly TextEdit _baslik = new();
    private readonly MemoEdit _aciklama = new();
    private readonly System.Windows.Forms.ComboBox _kategori = new();
    private readonly System.Windows.Forms.ComboBox _oncelik = new();
    private readonly SimpleButton _oneri = new();
    private readonly SimpleButton _kaydet = new();
    private readonly Label _sonuc = new();
    private readonly List<string> _fotografYollari = new();
    private readonly SimpleButton _fotoSec = new();
    private readonly FlowLayoutPanel _fotografAlan = new() { Dock = DockStyle.Fill, WrapContents = false, AutoScroll = true };
    private readonly Label _fotoSayac = new();
    private readonly System.Windows.Forms.ProgressBar _ilerleme = new() { Dock = DockStyle.Fill, Visible = false };
    private const int FotografSiniri = 3;

    public ArizaBildirimFormu(OturumBilgisi oturum)
    {
        _oturum = oturum;

        Text = "YurtDestek | Yeni arıza bildir";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(760, 690);
        MinimumSize = new Size(620, 545);
        BackColor = Color.White;

        var form = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 13,
            Padding = new Padding(22),
            Tag = YurtTema.Kart
        };

        form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        void TamSatir(Control kontrol, int satir)
        {
            form.Controls.Add(kontrol, 0, satir);
            form.SetColumnSpan(kontrol, 2);
        }

        int[] satirlar = { 50, 30, 44, 30, 115, 30, 45, 50, 70, 34, 156, 28, 56 };

        foreach (int yukseklik in satirlar)
            form.RowStyles.Add(
                new RowStyle(SizeType.Absolute, yukseklik));

        TamSatir(Etiket("Yeni arıza bildir", 23), 0);
        TamSatir(Etiket("Arıza başlığı"), 1);

        _baslik.Dock = DockStyle.Fill;
        _baslik.Properties.AutoHeight = false;
        _baslik.Properties.MaxLength = 200;
        _baslik.Properties.NullValuePrompt = "Örn. Kalorifer çalışmıyor";
        TamSatir(_baslik, 2);

        TamSatir(Etiket("Açıklama"), 3);

        _aciklama.Dock = DockStyle.Fill;
        _aciklama.Properties.MaxLength = 4000;
        _aciklama.Properties.NullValuePrompt = "Yaşadığınız sorunu kısaca açıklayın.";
        TamSatir(_aciklama, 4);

        form.Controls.Add(Etiket("Kategori"), 0, 5);

        _kategori.Dock = DockStyle.Fill;
        _kategori.DropDownStyle = ComboBoxStyle.DropDownList;
        form.Controls.Add(_kategori, 0, 6);

        form.Controls.Add(Etiket("Öncelik"), 1, 5);

        _oncelik.Dock = DockStyle.Fill;
        _oncelik.DropDownStyle = ComboBoxStyle.DropDownList;

        _oncelik.Items.AddRange(
            new object[] { "Düşük", "Normal", "Yüksek", "Acil" });

        _oncelik.SelectedIndex = 1;
        form.Controls.Add(_oncelik, 1, 6);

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
        _fotoSec.Size = new Size(165, 38);

        _fotoSec.Click += (_, _) => FotografSec();

        var fotoTemizle = new SimpleButton
        {
            Text = "Fotoğrafları temizle",
            Size = new Size(165, 38)
        };

        fotoTemizle.Click += (_, _) =>
        {
            if (_kaydediliyor) return;
            _fotografYollari.Clear();
            FotograflariGoster();
        };

        islemler.Controls.Add(_oneri);
        islemler.Controls.Add(_fotoSec);
        islemler.Controls.Add(fotoTemizle);

        TamSatir(islemler, 7);

        _sonuc.Text = "Kategori ve öncelik önerisi burada gösterilecek.";
        _sonuc.Dock = DockStyle.Fill;
        _sonuc.Tag = YurtTema.Soluk;
        _sonuc.Padding = new Padding(5);
        _sonuc.Font = new Font("Segoe UI", 10);
        TamSatir(_sonuc, 8);

        var butonlar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft
        };

        _kaydet.Text = "Arızayı bildir";
        _kaydet.Tag = YurtTema.AnaButon;
        _kaydet.Size = new Size(160, 40);
        _kaydet.Enabled = false;

        _kaydet.Click += async (_, _) =>
            await KaydetAsync();

        var vazgec = new SimpleButton
        {
            Text = "Vazgeç",
            Size = new Size(100, 40)
        };

        vazgec.Click += (_, _) =>
        {
            if (_kaydediliyor || _oneriBekliyor) return;
            if (TopLevel) DialogResult = DialogResult.Cancel;
            else
            {
                Temizle();
                SayfaTamamlandi?.Invoke(this, false);
            }
        };
        butonlar.Controls.Add(_kaydet);
        butonlar.Controls.Add(vazgec);

        _fotoSayac.Font = new Font("Segoe UI", 11, FontStyle.Bold);
        _fotoSayac.Dock = DockStyle.Fill;
        TamSatir(_fotoSayac, 9);
        TamSatir(_fotografAlan, 10);
        TamSatir(_ilerleme, 11);
        TamSatir(butonlar, 12);
        var dis = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(18) };
        form.Dock = DockStyle.None;
        form.Height = satirlar.Sum() + 54;
        dis.Controls.Add(form);
        void Yerlesim()
        {
            int genislik = Math.Max(550, Math.Min(1080, dis.ClientSize.Width - 38));
            form.Width = genislik;
            form.Location = new Point(Math.Max(12, (dis.ClientSize.Width-genislik)/2), 18);
            dis.AutoScrollMinSize = new Size(genislik + 32, form.Height + 36);
        }
        dis.SizeChanged += (_, _) => Yerlesim();
        Controls.Add(dis);
        Yerlesim();
        FotograflariGoster();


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
        _oneriBekliyor = true;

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
            _oneriBekliyor = false;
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
        if (_kaydediliyor) return;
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
        _kaydediliyor = true;
        _fotografAlan.Enabled = false;
        _ilerleme.Value = 0;
        _ilerleme.Visible = _fotografYollari.Count > 0;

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
                int denenen = 0;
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
                    _ilerleme.Value = ++denenen * 100 / secilenFotograflar.Length;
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

            if (TopLevel) DialogResult = DialogResult.OK;
            else
            {
                Temizle();
                SayfaTamamlandi?.Invoke(this, true);
            }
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
            _kaydediliyor = false;
            _fotografAlan.Enabled = true;
            _ilerleme.Visible = false;
            _fotoSec.Enabled = _fotografYollari.Count < FotografSiniri;
        }
    }

    private void Temizle()
    {
        _baslik.Text = _aciklama.Text = "";
        _kategori.SelectedIndex = -1;
        _oncelik.SelectedIndex = 1;
        _fotografYollari.Clear();
        FotograflariGoster();
        _sonuc.Text = "Kategori ve öncelik önerisi burada gösterilecek.";
    }

    private void FotoKontrolleriniTemizle()
    {
        foreach (Control kart in _fotografAlan.Controls.Cast<Control>().ToArray())
        {
            foreach (var pb in kart.Controls.OfType<PictureBox>())
            {
                pb.Image?.Dispose(); pb.Image = null;
            }
            _fotografAlan.Controls.Remove(kart);
            kart.Dispose();
        }
    }

    private static Bitmap Onizleme(string dosya, int enBuyuk)
    {
        using var akis = File.OpenRead(dosya);
        using var image = Image.FromStream(akis, true, true);
        if (image.Width > 10000 || image.Height > 10000 || (long)image.Width * image.Height > 30000000)
            throw new InvalidOperationException("Fotoğrafın çözünürlüğü çok yüksek.");
        double oran = Math.Min(1, (double)enBuyuk / Math.Max(image.Width, image.Height));
        return new Bitmap(image, Math.Max(1, (int)(image.Width * oran)), Math.Max(1, (int)(image.Height * oran)));
    }

    private void FotograflariGoster()
    {
        FotoKontrolleriniTemizle();
        _fotoSayac.Text = $"Arıza fotoğrafları (isteğe bağlı)  ·  {_fotografYollari.Count}/{FotografSiniri}";
        foreach (string yol in _fotografYollari.ToArray())
        {
            var kart = new Panel { Width = 205, Height = 142, Tag = YurtTema.Kart, Padding = new Padding(4) };
            var resim = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, Cursor = Cursors.Hand };
            try { resim.Image = Onizleme(yol, 420); } catch { }
            resim.Disposed += (_, _) => resim.Image?.Dispose();
            resim.Click += (_, _) =>
            {
                try
                {
                    using var f = new YurtFormu { Text = Path.GetFileName(yol), ClientSize = new Size(860, 620), StartPosition = FormStartPosition.CenterParent };
                    using var buyuk = Onizleme(yol, 1400);
                    var pb = new PictureBox { Dock = DockStyle.Fill, Image = buyuk, SizeMode = PictureBoxSizeMode.Zoom };
                    f.Controls.Add(pb); f.ShowDialog(this); pb.Image = null;
                }
                catch { XtraMessageBox.Show("Fotoğraf açılamadı."); }
            };
            var sil = new SimpleButton { Dock = DockStyle.Bottom, Height = 32, Text = "Fotoğrafı kaldır" };
            sil.Click += (_, _) => { if (_kaydediliyor) return; _fotografYollari.Remove(yol); FotograflariGoster(); };
            kart.Controls.Add(resim); kart.Controls.Add(sil);
            _fotografAlan.Controls.Add(kart);
        }
        if (_fotografYollari.Count < FotografSiniri)
        {
            var ekle = new SimpleButton { Text = "+ Fotoğraf ekle", Width = 205, Height = 136 };
            ekle.Click += (_, _) => FotografSec();
            _fotografAlan.Controls.Add(ekle);
        }
        _fotoSec.Enabled = !_kaydediliyor && _fotografYollari.Count < FotografSiniri;
        if (IsHandleCreated && !IsDisposed) YurtTema.Uygula(this);
    }

    private void FotografSec()
    {
        if (_kaydediliyor || _fotografYollari.Count >= FotografSiniri) return;
        using var pencere = new System.Windows.Forms.OpenFileDialog
        {
            Title = "Arıza fotoğraflarını seçin (Ctrl ile birden fazla seçebilirsiniz)",
            Filter = "Görseller|*.jpg;*.jpeg;*.png", Multiselect = true, CheckFileExists = true
        };
        if (pencere.ShowDialog(this) != DialogResult.OK) return;
        var yeni = pencere.FileNames.Where(x => !_fotografYollari.Contains(x, StringComparer.OrdinalIgnoreCase)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (yeni.Count + _fotografYollari.Count > FotografSiniri)
        {
            XtraMessageBox.Show($"En fazla {FotografSiniri} fotoğraf ekleyebilirsiniz. Kalan: {FotografSiniri - _fotografYollari.Count}.");
            return;
        }
        foreach (var dosya in yeni)
        {
            try
            {
                if (new FileInfo(dosya).Length > 5 * 1024 * 1024)
                    throw new InvalidOperationException("Her fotoğraf en fazla 5 MB olabilir.");
                using var test = Onizleme(dosya, 200);
            }
            catch { XtraMessageBox.Show($"{Path.GetFileName(dosya)} geçersiz, çok büyük veya okunamıyor."); return; }
        }
        _fotografYollari.AddRange(yeni);
        FotograflariGoster();
    }
}
