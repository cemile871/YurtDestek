using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using YurtDestek.Core.Enums;
using System.Drawing;
using System.Windows.Forms;

namespace YurtDestek.Desktop;

public class OgrenciPanelFormu : XtraForm
{
    private readonly OturumBilgisi _oturum;

    private readonly GridControl _grid = new();
    private readonly Label _toplam = new();
    private readonly Label _acik = new();
    private readonly Label _cozulmus = new();
    private readonly SimpleButton _yenile = new();

    public OgrenciPanelFormu(OturumBilgisi oturum)
    {
        _oturum = oturum;

        Text = "YurtDestek | Öğrenci paneli";
        ClientSize = new Size(1000, 650);
        MinimumSize = new Size(850, 550);
        StartPosition = FormStartPosition.CenterScreen;

        var govde = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(20),
            BackColor = Color.FromArgb(240, 244, 248)
        };

        govde.RowStyles.Add(new RowStyle(SizeType.Absolute, 65));
        govde.RowStyles.Add(new RowStyle(SizeType.Absolute, 105));
        govde.RowStyles.Add(new RowStyle(SizeType.Absolute, 55));
        govde.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var karsilama = new Label
        {
            Text = "Hoş geldiniz, " + oturum.AdSoyad,
            Font = new Font("Segoe UI", 19, FontStyle.Bold),
            ForeColor = Color.FromArgb(20, 46, 70),
            Dock = DockStyle.Fill
        };

        govde.Controls.Add(karsilama, 0, 0);

        var kartlar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1
        };

        for (int i = 0; i < 3; i++)
            kartlar.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 33.33f));

        kartlar.Controls.Add(
            Kart("Toplam arıza", _toplam, Color.DarkSlateBlue), 0, 0);

        kartlar.Controls.Add(
            Kart("Açık arıza", _acik, Color.DarkOrange), 1, 0);

        kartlar.Controls.Add(
            Kart("Çözülmüş", _cozulmus, Color.SeaGreen), 2, 0);

        govde.Controls.Add(kartlar, 0, 1);

        var araclar = new Panel
        {
            Dock = DockStyle.Fill
        };

        var listeBaslik = new Label
        {
            Text = "Arızalarım",
            Font = new Font("Segoe UI", 16, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(0, 12)
        };

        _yenile.Text = "Yenile";
        _yenile.Dock = DockStyle.Right;
        _yenile.Width = 110;

        _yenile.Click += async (_, _) =>
            await ArizalariYukleAsync();

        araclar.Controls.Add(listeBaslik);
        araclar.Controls.Add(_yenile);

        var btnYeniAriza = new SimpleButton
        {
            Text = "+ Arıza bildir",
            Dock = DockStyle.Right,
            Width = 160
        };

        btnYeniAriza.Click += async (_, _) =>
        {
            using var pencere = new ArizaBildirimFormu(_oturum);

            if (pencere.ShowDialog(this) == DialogResult.OK)
                await ArizalariYukleAsync();
        };

        araclar.Controls.Add(btnYeniAriza);

        govde.Controls.Add(araclar, 0, 2);

        var view = new GridView(_grid);

        _grid.MainView = view;
        _grid.Dock = DockStyle.Fill;

        view.OptionsBehavior.Editable = false;
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsView.ShowIndicator = false;
        view.OptionsView.ShowAutoFilterRow = true;

        view.Columns.AddVisible("Id", "No");
        view.Columns.AddVisible("Baslik", "Arıza");
        view.Columns.AddVisible("Kategori", "Kategori");
        view.Columns.AddVisible("Durum", "Durum");
        view.Columns.AddVisible("Oncelik", "Öncelik");
        view.Columns.AddVisible("Tarih", "Bildirim tarihi");
        var btnDetay = new SimpleButton
        {
            Text = "Detayı görüntüle",
            Dock = DockStyle.Right,
            Width = 150
        };

        void DetayAc()
        {
            if (view.FocusedRowHandle < 0 ||
                view.GetFocusedRowCellValue("Id") is not int id)
            {
                XtraMessageBox.Show("Lütfen bir arıza seçin.");
                return;
            }

            using var pencere = new ArizaDetayFormu(_oturum, id);
            pencere.ShowDialog(this);
        }
        ;

        btnDetay.Click += (_, _) => DetayAc();

        view.DoubleClick += (_, _) => DetayAc();

        araclar.Controls.Add(btnDetay);
        var btnIslem = new SimpleButton
        {
            Text = "Arıza işlemleri",
            Dock = DockStyle.Right,
            Width = 130
        };

        btnIslem.Click += async (_, _) =>
        {
            if (view.FocusedRowHandle < 0 ||
                view.GetFocusedRowCellValue("Id") is not int id)
            {
                XtraMessageBox.Show("Lütfen bir arıza seçin.");
                return;
            }

            btnIslem.Enabled = false;

            try
            {
                var ariza = await ArizaDetayApiClient
                    .ArizaGetirAsync(_oturum, id);

                using var pencere =
                    new ArizaIslemFormu(_oturum, ariza);

                if (pencere.ShowDialog(this) == DialogResult.OK)
                    await ArizalariYukleAsync();
            }
            catch
            {
                XtraMessageBox.Show("Arıza bilgileri alınamadı.");
            }
            finally
            {
                btnIslem.Enabled = true;
            }
        };

        araclar.Controls.Add(btnIslem);

        govde.Controls.Add(_grid, 0, 3);

        var ust = new Panel
        {
            Dock = DockStyle.Top,
            Height = 65,
            BackColor = Color.FromArgb(20, 46, 70)
        };

        var baslik = new Label
        {
            Text = "YurtDestek | Öğrenci",
            Font = new Font("Segoe UI", 19, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(20, 14)
        };

        var cikis = new SimpleButton
        {
            Text = "Çıkış yap",
            Dock = DockStyle.Right,
            Width = 110
        };

        cikis.Click += (_, _) =>
            DialogResult = DialogResult.OK;

        ust.Controls.Add(baslik);
        ust.Controls.Add(cikis);
        var btnBildirim = new SimpleButton
        {
            Text = "Bildirimler",
            Dock = DockStyle.Right,
            Width = 130
        };

        btnBildirim.Click += (_, _) =>
        {
            using var pencere = new BildirimFormu(_oturum);
            pencere.ShowDialog(this);
        };

        ust.Controls.Add(btnBildirim);

        Controls.Add(govde);
        Controls.Add(ust);

        Shown += async (_, _) =>
            await ArizalariYukleAsync();
    }

    private static Panel Kart(
        string baslik, Label deger, Color renk)
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Padding = new Padding(15, 10, 15, 10),
            Margin = new Padding(5)
        };

        var etiket = new Label
        {
            Text = baslik,
            Dock = DockStyle.Top,
            Height = 25,
            Font = new Font("Segoe UI", 11),
            ForeColor = Color.DimGray
        };

        deger.Text = "—";
        deger.Dock = DockStyle.Fill;
        deger.Font = new Font("Segoe UI", 24, FontStyle.Bold);
        deger.ForeColor = renk;

        panel.Controls.Add(deger);
        panel.Controls.Add(etiket);

        return panel;
    }

    private async Task ArizalariYukleAsync()
    {
        _yenile.Enabled = false;

        try
        {
            var arizalar = await ArizaApiClient
                .ListeleAsync(_oturum);

            _toplam.Text = arizalar.Count.ToString();

            _acik.Text = arizalar.Count(x =>
                x.Durum is ArizaDurumu.Bildirildi
                or ArizaDurumu.Inceleniyor
                or ArizaDurumu.PersonelAtandi
                or ArizaDurumu.Islemde
                or ArizaDurumu.TekrarAcildi).ToString();

            _cozulmus.Text = arizalar.Count(x =>
                x.Durum is ArizaDurumu.Cozuldu
                or ArizaDurumu.Kapatildi).ToString();

            _grid.DataSource = arizalar.Select(x => new
            {
                x.Id,
                x.Baslik,
                x.Kategori,
                Durum = DurumMetni(x.Durum),
                Oncelik = x.Oncelik switch
                {
                    Oncelik.Dusuk => "Düşük",
                    Oncelik.Yuksek => "Yüksek",
                    Oncelik.Acil => "Acil",
                    _ => "Normal"
                },
                Tarih = x.OlusturmaTarihi
                    .ToLocalTime().ToString("dd.MM.yyyy HH:mm")
            }).ToList();
        }
        catch (Exception)
        {
            XtraMessageBox.Show(
                "Arızalar yüklenemedi. Bağlantınızı kontrol edin veya yeniden giriş yapın.");
        }
        finally
        {
            _yenile.Enabled = true;
        }
    }

    private static string DurumMetni(ArizaDurumu durum)
    {
        return durum switch
        {
            ArizaDurumu.Bildirildi => "Bildirildi",
            ArizaDurumu.Inceleniyor => "İnceleniyor",
            ArizaDurumu.PersonelAtandi => "Personel atandı",
            ArizaDurumu.Islemde => "İşlemde",
            ArizaDurumu.Cozuldu => "Çözüldü",
            ArizaDurumu.Kapatildi => "Kapatıldı",
            ArizaDurumu.TekrarAcildi => "Tekrar açıldı",
            ArizaDurumu.IptalEdildi => "İptal edildi",
            _ => durum.ToString()
        };
    }
}