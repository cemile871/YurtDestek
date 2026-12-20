using DevExpress.XtraEditors;
using System.Drawing;
using System.Windows.Forms;
using YurtDestek.Core.Enums;

namespace YurtDestek.Desktop;

public class YoneticiArizaIslemFormu : YurtFormu
{
    private readonly OturumBilgisi _oturum;
    private readonly ArizaApiKaydi _ariza;

    private readonly System.Windows.Forms.ComboBox _personeller = new();
    private readonly MemoEdit _aciklama = new();

    private readonly TableLayoutPanel _govde = new();

    public YoneticiArizaIslemFormu(
        OturumBilgisi oturum, ArizaApiKaydi ariza)
    {
        _oturum = oturum;
        _ariza = ariza;

        Text = "YurtDestek | Arıza yönetimi";
        ClientSize = new Size(720, 730);
        MinimumSize = new Size(570, 480);
        StartPosition = FormStartPosition.CenterParent;

        _govde.Dock = DockStyle.Fill;
        _govde.ColumnCount = 1;
        _govde.Padding = new Padding(25);
        _govde.AutoScroll = true;

        Controls.Add(_govde);

        EtiketEkle($"#{ariza.Id} - {ariza.Baslik}", 22, 55);
        EtiketEkle($"Oda: {ariza.Blok}-{ariza.OdaNumarasi}", 12, 35);
        EtiketEkle($"Öğrenci: {ariza.OgrenciAdSoyad}", 12, 35);
        EtiketEkle($"Durum: {YurtTema.DurumMetni(ariza.Durum)}", 12, 35);
        EtiketEkle(
    $"Atanan personel: {ariza.PersonelAdSoyad ?? "Henüz atanmadı"}",
    12, 35);

        var benzer = new SimpleButton
        {
            Text = "Aynı odadaki benzer arızaları göster"
        };

        benzer.Click += async (_, _) =>
            await CalistirAsync(BenzerArizalariGosterAsync);

        benzer.Enabled = ariza.Durum is
            ArizaDurumu.Bildirildi or
            ArizaDurumu.Inceleniyor or
            ArizaDurumu.PersonelAtandi or
            ArizaDurumu.Islemde or
            ArizaDurumu.TekrarAcildi;

        SatirEkle(benzer, 48);

        if (ariza.Durum is
    ArizaDurumu.Inceleniyor or
    ArizaDurumu.PersonelAtandi)
        {
            EtiketEkle("Önerilen teknik personeller", 12, 35);

            _personeller.DropDownStyle =
                ComboBoxStyle.DropDownList;

            SatirEkle(_personeller, 45);

            var ata = new SimpleButton
            {
                Text = ariza.Durum == ArizaDurumu.PersonelAtandi
    ? "Personeli değiştir"
    : "Personeli ata"
            };

            ata.Click += async (_, _) =>
                await CalistirAsync(PersonelAtaAsync);

            SatirEkle(ata, 48);

            Shown += async (_, _) =>
                await CalistirAsync(PersonelleriYukleAsync);
        }

        ArizaDurumu? sonrakiDurum = ariza.Durum switch
        {
            ArizaDurumu.Bildirildi => ArizaDurumu.Inceleniyor,
            ArizaDurumu.PersonelAtandi => ArizaDurumu.Islemde,
            ArizaDurumu.Islemde => ArizaDurumu.Cozuldu,
            ArizaDurumu.TekrarAcildi => ArizaDurumu.Inceleniyor,
            _ => null
        };

        if (sonrakiDurum.HasValue)
        {
            EtiketEkle("İşlem açıklaması (isteğe bağlı)", 12, 35);

            _aciklama.Properties.MaxLength = 2000;

            SatirEkle(_aciklama, 110);

            var durumButonu = new SimpleButton
            {
                Tag = YurtTema.AnaButon,
                Text = sonrakiDurum.Value switch
                {
                    ArizaDurumu.Inceleniyor => "İncelemeye al",
                    ArizaDurumu.Islemde => "İşleme başla",
                    ArizaDurumu.Cozuldu => "Çözüldü olarak işaretle",
                    _ => "Durumu güncelle"
                }
            };

            durumButonu.Click += async (_, _) =>
                await CalistirAsync(
                    () => DurumDegistirAsync(sonrakiDurum.Value));

            SatirEkle(durumButonu, 55);
        }

        var kapat = new SimpleButton
        {
            Text = "Kapat"
        };

        kapat.Click += (_, _) => Close();

        SatirEkle(kapat, 45);
    }

    private void EtiketEkle(string metin, int boyut, int yukseklik)
    {
        SatirEkle(new Label
        {
            Text = metin,
            Font = new Font("Segoe UI", boyut, FontStyle.Bold),
            ForeColor = Color.FromArgb(20, 46, 70)
        }, yukseklik);
    }

    private void SatirEkle(Control kontrol, int yukseklik)
    {
        int satir = _govde.RowCount++;

        _govde.RowStyles.Add(
            new RowStyle(SizeType.Absolute, yukseklik));

        kontrol.Dock = DockStyle.Fill;

        _govde.Controls.Add(kontrol, 0, satir);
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
                "İşlem gerçekleştirilemedi. Durumu ve bağlantıyı kontrol edin.");
        }
        finally
        {
            if (!IsDisposed)
                _govde.Enabled = true;
        }
    }

    private async Task PersonelleriYukleAsync()
    {
        _personeller.DisplayMember = "Gorunum";
        _personeller.ValueMember = "Id";

        var personeller =
            await YoneticiArizaApiClient.PersonelOnerileriAsync(
                _oturum, _ariza.Id);

        _personeller.DataSource = personeller;
        _personeller.SelectedIndex = -1;

        if (personeller.Count == 0)
        {
            XtraMessageBox.Show(
                "Şu anda uygun ve müsait teknik personel bulunmuyor.");
        }
    }
    private async Task PersonelAtaAsync()
    {
        if (_personeller.SelectedItem is not PersonelOneriKaydi secilen)
        {
            XtraMessageBox.Show("Uygun bir personel seçin.");
            return;
        }

        await YoneticiArizaApiClient.PersonelAtaAsync(
            _oturum, _ariza.Id, secilen.Id);

        XtraMessageBox.Show("Personel başarıyla atandı.");

        DialogResult = DialogResult.OK;
    }

    private async Task DurumDegistirAsync(ArizaDurumu durum)
    {
        string aciklama = _aciklama.Text.Trim();

       

        if (string.IsNullOrWhiteSpace(aciklama))
        {
            aciklama = durum switch
            {
                ArizaDurumu.Inceleniyor =>
                    "Arıza incelemeye alındı.",

                ArizaDurumu.Islemde =>
                    "Arıza için işleme başlandı.",
                ArizaDurumu.Cozuldu =>
                     "Arıza giderildi.",
                _ => "Arıza durumu güncellendi."
            };
        }

        await YoneticiArizaApiClient.DurumDegistirAsync(
            _oturum,
            _ariza.Id,
            (int)durum,
            aciklama);

        XtraMessageBox.Show("Arıza durumu güncellendi.");

        DialogResult = DialogResult.OK;
    }
    private async Task BenzerArizalariGosterAsync()
    {
        var arizalar =
            await YoneticiArizaApiClient.BenzerArizalarAsync(
                _oturum, _ariza.Id);

        string mesaj = arizalar.Count == 0
            ? "Aynı odada benzer açık arıza bulunamadı."
            : string.Join("\n\n", arizalar.Select(x =>
                $"#{x.ArizaId} - {x.Baslik}\n" +
                $"Benzerlik: %{x.BenzerlikYuzdesi:0.##}"));

        XtraMessageBox.Show(mesaj, "Benzer arızalar");
    }
}
