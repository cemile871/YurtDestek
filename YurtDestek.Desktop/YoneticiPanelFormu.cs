using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using System.Drawing;
using System.Windows.Forms;
using YurtDestek.Core.Enums;

namespace YurtDestek.Desktop;

public class YoneticiPanelFormu : XtraForm
{
    private readonly OturumBilgisi _oturum;

    private readonly GridControl _grid = new();

    private readonly Label _toplam = new();
    private readonly Label _acik = new();
    private readonly Label _cozulmus = new();
    private readonly Label _acil = new();

    public YoneticiPanelFormu(OturumBilgisi oturum)
    {
        _oturum = oturum;

        Text = "YurtDestek | Yönetici paneli";
        ClientSize = new Size(1200, 700);
        MinimumSize = new Size(900, 550);
        StartPosition = FormStartPosition.CenterScreen;

        var ana = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0)
        };

        ana.ColumnStyles.Add(
            new ColumnStyle(SizeType.Absolute, 195));

        ana.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 100));

        Controls.Add(ana);

        var menu = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            BackColor = Color.FromArgb(20, 46, 70),
            Padding = new Padding(12)
        };

        var marka = new Label
        {
            Text = "YurtDestek",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 17, FontStyle.Bold),
            Size = new Size(170, 70)
        };

        menu.Controls.Add(marka);

        menu.Controls.Add(MenuButonu("Arıza yönetimi", async () =>
            await ArizalariYukleAsync()));
        menu.Controls.Add(MenuButonu("Öğrenciler", () =>
        {
            using var pencere = new OgrenciYonetimFormu(_oturum);
            pencere.ShowDialog(this);
            return Task.CompletedTask;
        }));

        menu.Controls.Add(MenuButonu("Odalar", () =>
        {
            using var pencere = new OdaYonetimFormu(_oturum);
            pencere.ShowDialog(this);
            return Task.CompletedTask;
        }));

        menu.Controls.Add(MenuButonu("Teknik personel", () =>
        {
            using var pencere = new PersonelYonetimFormu(_oturum);
            pencere.ShowDialog(this);
            return Task.CompletedTask;
        }));

        menu.Controls.Add(MenuButonu("Raporlar ve istatistik", () =>
        {
            using var pencere = new RaporFormu(_oturum);
            pencere.ShowDialog(this);
            return Task.CompletedTask;
        }));

        menu.Controls.Add(MenuButonu("Bildirimler", () =>
        {
            using var pencere = new BildirimFormu(_oturum);
            pencere.ShowDialog(this);

            return Task.CompletedTask;
        }));

        menu.Controls.Add(MenuButonu("Çıkış yap", () =>
        {
            DialogResult = DialogResult.OK;
            return Task.CompletedTask;
        }));

        ana.Controls.Add(menu, 0, 0);

        var govde = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(20),
            BackColor = Color.FromArgb(240, 244, 248)
        };

        govde.RowStyles.Add(new RowStyle(SizeType.Absolute, 65));
        govde.RowStyles.Add(new RowStyle(SizeType.Absolute, 100));
        govde.RowStyles.Add(new RowStyle(SizeType.Absolute, 55));
        govde.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        ana.Controls.Add(govde, 1, 0);

        var baslik = new Label
        {
            Text = "Arıza yönetimi",
            Font = new Font("Segoe UI", 24, FontStyle.Bold),
            ForeColor = Color.FromArgb(20, 46, 70),
            Dock = DockStyle.Fill
        };

        govde.Controls.Add(baslik, 0, 0);

        var kartlar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1
        };

        for (int i = 0; i < 4; i++)
            kartlar.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 25));

        kartlar.Controls.Add(Kart("Toplam", _toplam, Color.DarkBlue), 0, 0);
        kartlar.Controls.Add(Kart("Açık", _acik, Color.DarkOrange), 1, 0);
        kartlar.Controls.Add(Kart("Çözülmüş", _cozulmus, Color.SeaGreen), 2, 0);
        kartlar.Controls.Add(Kart("Acil açık", _acil, Color.Firebrick), 3, 0);

        govde.Controls.Add(kartlar, 0, 1);

        var araclar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft
        };

        govde.Controls.Add(araclar, 0, 2);

        var view = new GridView(_grid);

        _grid.MainView = view;
        _grid.Dock = DockStyle.Fill;

        view.OptionsBehavior.Editable = false;
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsView.ShowAutoFilterRow = true;
        view.OptionsView.ColumnAutoWidth = false;

        view.Columns.AddVisible("Id", "No").Width = 55;
        view.Columns.AddVisible("Oda", "Oda").Width = 90;
        view.Columns.AddVisible("Ogrenci", "Öğrenci").Width = 150;
        view.Columns.AddVisible("Baslik", "Arıza").Width = 190;
        view.Columns.AddVisible("Kategori", "Kategori").Width = 110;
        view.Columns.AddVisible("Durum", "Durum").Width = 110;
        view.Columns.AddVisible("Oncelik", "Öncelik").Width = 90;
        view.Columns.AddVisible("Personel", "Personel").Width = 140;

        govde.Controls.Add(_grid, 0, 3);

        var yenile = new SimpleButton
        {
            Text = "Yenile",
            Size = new Size(100, 40)
        };

        yenile.Click += async (_, _) => await ArizalariYukleAsync();

        var detay = new SimpleButton
        {
            Text = "Detayı görüntüle",
            Size = new Size(145, 40)
        };

        detay.Click += (_, _) =>
        {
            if (view.GetFocusedRowCellValue("Id") is int id)
            {
                using var pencere =
                    new ArizaDetayFormu(_oturum, id);

                pencere.ShowDialog(this);
            }
        };

        var yonet = new SimpleButton
        {
            Text = "Arızayı yönet",
            Size = new Size(145, 40)
        };

        yonet.Click += async (_, _) =>
        {
            if (view.GetFocusedRowCellValue("Id") is not int id)
            {
                XtraMessageBox.Show("Lütfen bir arıza seçin.");
                return;
            }

            yonet.Enabled = false;

            try
            {
                var ariza = await ArizaDetayApiClient
                    .ArizaGetirAsync(_oturum, id);

                using var pencere =
                    new YoneticiArizaIslemFormu(_oturum, ariza);

                if (pencere.ShowDialog(this) == DialogResult.OK)
                    await ArizalariYukleAsync();
            }
            catch
            {
                XtraMessageBox.Show("Arıza bilgileri alınamadı.");
            }
            finally
            {
                yonet.Enabled = true;
            }
        };

        araclar.Controls.Add(yonet);
        araclar.Controls.Add(detay);
        araclar.Controls.Add(yenile);

        Shown += async (_, _) => await ArizalariYukleAsync();
    }

    private SimpleButton MenuButonu(string metin, Func<Task> islem)
    {
        var buton = new SimpleButton
        {
            Text = metin,
            Size = new Size(165, 45),
            Margin = new Padding(0, 4, 0, 4)
        };

        buton.Click += async (_, _) => await islem();

        return buton;
    }

    private static Panel Kart(
        string baslik, Label deger, Color renk)
    {
        var panel = new Panel
        {
            BackColor = Color.White,
            Dock = DockStyle.Fill,
            Padding = new Padding(12),
            Margin = new Padding(5)
        };

        var etiket = new Label
        {
            Text = baslik,
            Dock = DockStyle.Top,
            Height = 25,
            Font = new Font("Segoe UI", 11)
        };

        deger.Text = "—";
        deger.Font = new Font("Segoe UI", 24, FontStyle.Bold);
        deger.ForeColor = renk;
        deger.Dock = DockStyle.Fill;

        panel.Controls.Add(deger);
        panel.Controls.Add(etiket);

        return panel;
    }

    private static bool AcikMi(ArizaApiKaydi ariza)
    {
        return ariza.Durum is
            ArizaDurumu.Bildirildi or
            ArizaDurumu.Inceleniyor or
            ArizaDurumu.PersonelAtandi or
            ArizaDurumu.Islemde or
            ArizaDurumu.TekrarAcildi;
    }

    private async Task ArizalariYukleAsync()
    {
        try
        {
            var arizalar =
                await ArizaApiClient.ListeleAsync(_oturum);

            _toplam.Text = arizalar.Count.ToString();

            _acik.Text =
                arizalar.Count(AcikMi).ToString();

            _cozulmus.Text = arizalar.Count(x =>
                x.Durum is ArizaDurumu.Cozuldu
                or ArizaDurumu.Kapatildi).ToString();

            _acil.Text = arizalar.Count(x =>
                AcikMi(x) && x.Oncelik == Oncelik.Acil)
                .ToString();

            _grid.DataSource = arizalar.Select(x => new
            {
                x.Id,
                Oda = x.Blok + "-" + x.OdaNumarasi,
                Ogrenci = x.OgrenciAdSoyad,
                x.Baslik,
                x.Kategori,
                Durum = x.Durum.ToString(),
                Oncelik = x.Oncelik.ToString(),
                Personel = x.PersonelAdSoyad ?? "Atanmadı"
            }).ToList();
        }
        catch
        {
            XtraMessageBox.Show("Arızalar yüklenemedi.");
        }
    }
}