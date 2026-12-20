using DevExpress.XtraEditors;
using System.Drawing;
using System.Windows.Forms;
using YurtDestek.Core.Enums;

namespace YurtDestek.Desktop;

public class ArizaIslemFormu : YurtFormu
{
    private readonly OturumBilgisi _oturum;
    private readonly ArizaApiKaydi _ariza;

    private readonly TextEdit _baslik = new();
    private readonly MemoEdit _aciklama = new();

    private readonly System.Windows.Forms.ComboBox
        _kategori = new();

    private readonly System.Windows.Forms.ComboBox
        _oncelik = new();

    private readonly System.Windows.Forms.ComboBox
        _puan = new();

    private readonly MemoEdit _yorum = new();

    private readonly FlowLayoutPanel _butonlar = new();

    private readonly TableLayoutPanel _govde = new();

    public ArizaIslemFormu(
        OturumBilgisi oturum,
        ArizaApiKaydi ariza)
    {
        _oturum = oturum;
        _ariza = ariza;

        Text = "YurtDestek | Arıza işlemleri";
        ClientSize = new Size(720, 650);
        MinimumSize = new Size(580, 500);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.White;

        _govde.Dock = DockStyle.Fill;
        _govde.ColumnCount = 1;
        _govde.AutoScroll = true;
        _govde.Padding = new Padding(25);

        Controls.Add(_govde);

        SatirEkle(UstBaslik(
            $"#{ariza.Id} - {ariza.Baslik}", 22), 55);

        SatirEkle(UstBaslik(
            $"Mevcut durum: {YurtTema.DurumMetni(ariza.Durum)}", 11), 35);

        if (ariza.Durum == ArizaDurumu.Bildirildi)
        {
            DuzenlemeEkraniHazirla();
        }
        else if (ariza.Durum == ArizaDurumu.Cozuldu)
        {
            DegerlendirmeEkraniHazirla();
        }
        else
        {
            SatirEkle(UstBaslik(
                "Bu durumdaki arızaya işlem yapılamaz.", 12), 70);
        }

        _butonlar.Dock = DockStyle.Fill;
        _butonlar.FlowDirection = FlowDirection.RightToLeft;

        var kapat = new SimpleButton
        {
            Text = "Kapat",
            Size = new Size(100, 40)
        };

        kapat.Click += (_, _) => Close();

        _butonlar.Controls.Add(kapat);
        SatirEkle(_butonlar, 60);
    }

    private static Label UstBaslik(string metin, int boyut)
    {
        return new Label
        {
            Text = metin,
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", boyut, FontStyle.Bold),
            ForeColor = Color.FromArgb(20, 46, 70)
        };
    }

    private void SatirEkle(Control kontrol, int yukseklik)
    {
        int satir = _govde.RowCount++;

        _govde.RowStyles.Add(
            new RowStyle(SizeType.Absolute, yukseklik));

        kontrol.Dock = DockStyle.Fill;
        _govde.Controls.Add(kontrol, 0, satir);
    }

    private void ButonEkle(string metin, Func<Task> islem)
    {
        var buton = new SimpleButton
        {
            Text = metin,
            Size = new Size(200, 40)
        };

        buton.Click += async (_, _) =>
        {
            _govde.Enabled = false;

            try
            {
                await islem();
            }
            catch (InvalidOperationException ex)
            {
                XtraMessageBox.Show(ex.Message);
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
        };

        _butonlar.Controls.Add(buton);
    }

    private void DuzenlemeEkraniHazirla()
    {
        SatirEkle(UstBaslik("Başlık", 11), 28);

        _baslik.Text = _ariza.Baslik;
        _baslik.Properties.AutoHeight = false;
        _baslik.Properties.MaxLength = 200;

        SatirEkle(_baslik, 42);

        SatirEkle(UstBaslik("Açıklama", 11), 28);

        _aciklama.Text = _ariza.Aciklama;
        _aciklama.Properties.MaxLength = 4000;

        SatirEkle(_aciklama, 125);

        SatirEkle(UstBaslik("Kategori", 11), 28);

        _kategori.DropDownStyle = ComboBoxStyle.DropDownList;
        SatirEkle(_kategori, 40);

        SatirEkle(UstBaslik("Öncelik", 11), 28);

        _oncelik.DropDownStyle = ComboBoxStyle.DropDownList;

        _oncelik.Items.AddRange(
            new object[] { "Düşük", "Normal", "Yüksek", "Acil" });

        _oncelik.SelectedIndex = (int)_ariza.Oncelik - 1;

        SatirEkle(_oncelik, 40);

        ButonEkle("Değişiklikleri kaydet", GuncelleAsync);
        ButonEkle("Arızayı sil", SilAsync);

        Shown += async (_, _) =>
        {
            _govde.Enabled = false;

            try
            {
                _kategori.DisplayMember = "Ad";
                _kategori.ValueMember = "Id";

                _kategori.DataSource =
                    await ArizaBildirimApiClient
                        .KategorilerAsync(_oturum);

                _kategori.SelectedValue = _ariza.KategoriId;
            }
            catch
            {
                XtraMessageBox.Show("Kategoriler yüklenemedi.");
            }
            finally
            {
                _govde.Enabled = true;
            }
        };
    }

    private void DegerlendirmeEkraniHazirla()
    {
        SatirEkle(UstBaslik(
            "Arızanız çözüldü mü?", 17), 50);

        SatirEkle(UstBaslik("Çözüm puanı", 11), 30);

        _puan.DropDownStyle = ComboBoxStyle.DropDownList;

        _puan.Items.AddRange(new object[]
        {
            "1 - Çok kötü",
            "2 - Kötü",
            "3 - Orta",
            "4 - İyi",
            "5 - Çok iyi"
        });

        _puan.SelectedIndex = 4;

        SatirEkle(_puan, 45);

        SatirEkle(UstBaslik(
            "Yorumunuz / Tekrar açma gerekçeniz", 11), 45);

        _yorum.Properties.MaxLength = 2000;

        SatirEkle(_yorum, 155);

        ButonEkle("Çözümü onayla", OnaylaAsync);
        ButonEkle("Tekrar aç", TekrarAcAsync);
    }

    private async Task GuncelleAsync()
    {
        if (string.IsNullOrWhiteSpace(_baslik.Text) ||
            string.IsNullOrWhiteSpace(_aciklama.Text))
        {
            XtraMessageBox.Show(
                "Başlık ve açıklama boş bırakılamaz.");

            return;
        }

        if (_kategori.SelectedItem is not KategoriSecenek kategori)
        {
            XtraMessageBox.Show("Kategori seçin.");
            return;
        }

        await ArizaIslemApiClient.GuncelleAsync(
            _oturum,
            _ariza.Id,
            _baslik.Text.Trim(),
            _aciklama.Text.Trim(),
            kategori.Id,
            _oncelik.SelectedIndex + 1);

        XtraMessageBox.Show("Arıza güncellendi.");

        DialogResult = DialogResult.OK;
    }

    private async Task SilAsync()
    {
        var cevap = XtraMessageBox.Show(
            "Bu arıza bildirimini silmek istediğinize emin misiniz?",
            "Arıza sil",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (cevap != DialogResult.Yes)
            return;

        await ArizaIslemApiClient.SilAsync(
            _oturum, _ariza.Id);

        XtraMessageBox.Show("Arıza silindi.");

        DialogResult = DialogResult.OK;
    }

    private async Task OnaylaAsync()
    {
        var cevap = XtraMessageBox.Show(
            "Arızanın çözüldüğünü onaylıyor musunuz?",
            "Çözümü onayla",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (cevap != DialogResult.Yes)
            return;

        await ArizaIslemApiClient.OnaylaAsync(
            _oturum,
            _ariza.Id,
            _puan.SelectedIndex + 1,
            _yorum.Text.Trim());

        XtraMessageBox.Show(
            "Çözüm onaylandı. Teşekkür ederiz.");

        DialogResult = DialogResult.OK;
    }

    private async Task TekrarAcAsync()
    {
        string gerekce = _yorum.Text.Trim();

        if (gerekce.Length < 5)
        {
            XtraMessageBox.Show(
                "Arızanın neden çözülmediğini açıklayın.");

            return;
        }

        await ArizaIslemApiClient.TekrarAcAsync(
            _oturum, _ariza.Id, gerekce);

        XtraMessageBox.Show(
            "Arıza tekrar açıldı.");

        DialogResult = DialogResult.OK;
    }
}
