using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using YurtDestek.Core.Enums;

namespace YurtDestek.Desktop;

public record RaporDegerlendirmeKaydi(
    int Id, int ArizaId, string ArizaBasligi,
    string OgrenciAdSoyad, string OdaNumarasi,
    int Puan, string? Yorum, DateTime Tarih);

public record RaporSatiri(
    string Bolum, string Kalem,
    int? Toplam, int? Acik, int? Cozulmus, int? Iptal,
    string Bilgi);

public class RaporFormu : XtraForm
{
    private readonly OturumBilgisi _oturum;
    private readonly DateTimePicker _baslangic = new();
    private readonly DateTimePicker _bitis = new();
    private readonly GridControl _grid = new();
    private readonly Label _toplam = new();
    private readonly Label _acik = new();
    private readonly Label _cozum = new();
    private readonly Label _memnuniyet = new();
    private readonly Label _bilgi = new();
    private readonly SimpleButton _yenile = new() { Text = "Raporu getir" };
    private readonly SimpleButton _pdf = new() { Text = "PDF aktar" };
    private readonly SimpleButton _excel = new() { Text = "Excel aktar" };
    private bool _yukleniyor;
    private bool _raporHazir;

    public RaporFormu(OturumBilgisi oturum)
    {
        _oturum = oturum;
        Text = "YurtDestek | Raporlar ve istatistik";
        ClientSize = new Size(1150, 730);
        MinimumSize = new Size(900, 560);
        StartPosition = FormStartPosition.CenterParent;

        var govde = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            Padding = new Padding(20),
            BackColor = Color.FromArgb(240, 244, 248)
        };
        govde.RowStyles.Add(new RowStyle(SizeType.Absolute, 55));
        govde.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
        govde.RowStyles.Add(new RowStyle(SizeType.Absolute, 105));
        govde.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        govde.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(govde);

        govde.Controls.Add(new Label
        {
            Text = "Raporlar ve istatistik",
            Font = new Font("Segoe UI", 23, FontStyle.Bold),
            ForeColor = Color.FromArgb(20, 46, 70),
            Dock = DockStyle.Fill
        }, 0, 0);

        var araclar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(0, 7, 0, 0)
        };
        _baslangic.Format = DateTimePickerFormat.Short;
        _bitis.Format = DateTimePickerFormat.Short;
        _baslangic.Width = _bitis.Width = 112;
        _baslangic.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        _bitis.Value = DateTime.Today;
        araclar.Controls.Add(new Label { Text = "Başlangıç", AutoSize = true, Margin = new Padding(3, 10, 3, 0) });
        araclar.Controls.Add(_baslangic);
        araclar.Controls.Add(new Label { Text = "Bitiş", AutoSize = true, Margin = new Padding(8, 10, 3, 0) });
        araclar.Controls.Add(_bitis);
        foreach (var buton in new[] { _yenile, _pdf, _excel })
        {
            buton.Size = new Size(115, 36);
            araclar.Controls.Add(buton);
        }
        govde.Controls.Add(araclar, 0, 1);

        var kartlar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1 };
        for (int i = 0; i < 4; i++)
            kartlar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        kartlar.Controls.Add(Kart("Toplam arıza", _toplam, Color.DarkBlue), 0, 0);
        kartlar.Controls.Add(Kart("Açık", _acik, Color.DarkOrange), 1, 0);
        kartlar.Controls.Add(Kart("Çözülmüş / kapalı", _cozum, Color.SeaGreen), 2, 0);
        kartlar.Controls.Add(Kart("Memnuniyet", _memnuniyet, Color.DarkSlateBlue), 3, 0);
        govde.Controls.Add(kartlar, 0, 2);

        _bilgi.Dock = DockStyle.Fill;
        _bilgi.ForeColor = Color.FromArgb(20, 46, 70);
        _bilgi.Font = new Font("Segoe UI", 10);
        _bilgi.Text = "Rapor hazırlanıyor...";
        govde.Controls.Add(_bilgi, 0, 3);

        var view = new GridView(_grid);
        _grid.MainView = view;
        _grid.Dock = DockStyle.Fill;
        view.OptionsBehavior.Editable = false;
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsView.ShowAutoFilterRow = false;
        view.OptionsView.ColumnAutoWidth = false;
        view.Columns.AddVisible("Bolum", "Bölüm").Width = 155;
        view.Columns.AddVisible("Kalem", "Gösterge / kayıt").Width = 220;
        view.Columns.AddVisible("Toplam", "Toplam").Width = 75;
        view.Columns.AddVisible("Acik", "Açık").Width = 65;
        view.Columns.AddVisible("Cozulmus", "Çözülmüş").Width = 85;
        view.Columns.AddVisible("Iptal", "İptal").Width = 65;
        view.Columns.AddVisible("Bilgi", "Açıklama / ölçüm").Width = 430;
        govde.Controls.Add(_grid, 0, 4);

        _yenile.Click += async (_, _) => await YukleAsync();
        _baslangic.ValueChanged += (_, _) => RaporGecersiz();
        _bitis.ValueChanged += (_, _) => RaporGecersiz();
        _pdf.Click += (_, _) => DisaAktar(true);
        _excel.Click += (_, _) => DisaAktar(false);
        _pdf.Enabled = _excel.Enabled = false;
        Shown += async (_, _) => await YukleAsync();
    }

    private static Panel Kart(string baslik, Label deger, Color renk)
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Padding = new Padding(12),
            Margin = new Padding(4)
        };
        var etiket = new Label
        {
            Text = baslik, Dock = DockStyle.Top, Height = 27,
            Font = new Font("Segoe UI", 11)
        };
        deger.Text = "—";
        deger.Dock = DockStyle.Fill;
        deger.ForeColor = renk;
        deger.Font = new Font("Segoe UI", 21, FontStyle.Bold);
        panel.Controls.Add(deger);
        panel.Controls.Add(etiket);
        return panel;
    }

    private void RaporGecersiz()
    {
        _raporHazir = false;
        _pdf.Enabled = _excel.Enabled = false;
        _bilgi.Text = "Tarih aralığı değişti. Raporu getir düğmesine basın.";
    }

    private static DateTime Yerel(DateTime tarih) =>
        tarih.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(tarih, DateTimeKind.Utc).ToLocalTime()
            : tarih.ToLocalTime();

    private static bool AcikMi(ArizaApiKaydi a) => a.Durum is
        ArizaDurumu.Bildirildi or ArizaDurumu.Inceleniyor or
        ArizaDurumu.PersonelAtandi or ArizaDurumu.Islemde or ArizaDurumu.TekrarAcildi;

    private static bool CozulmusMu(ArizaApiKaydi a) =>
        a.Durum is ArizaDurumu.Cozuldu or ArizaDurumu.Kapatildi;

    private static string OrtalamaSure(IEnumerable<ArizaApiKaydi> kaynak)
    {
        var saatler = kaynak.Where(a => CozulmusMu(a) &&
            a.CozulmeTarihi.HasValue &&
            Yerel(a.CozulmeTarihi.Value) >= Yerel(a.OlusturmaTarihi))
            .Select(a => (Yerel(a.CozulmeTarihi!.Value) - Yerel(a.OlusturmaTarihi)).TotalHours)
            .ToList();

        return saatler.Count == 0
            ? "Çözüm süresi verisi yok"
            : $"Ort. {saatler.Average():0.0} saat ({saatler.Count} kayıt)";
    }

    private static RaporSatiri Grupla(string bolum, string kalem, IEnumerable<ArizaApiKaydi> kaynak)
    {
        var liste = kaynak.ToList();
        return new RaporSatiri(bolum, kalem, liste.Count,
            liste.Count(AcikMi), liste.Count(CozulmusMu),
            liste.Count(a => a.Durum == ArizaDurumu.IptalEdildi),
            OrtalamaSure(liste));
    }

    private async Task YukleAsync()
    {
        if (_yukleniyor) return;
        var bas = _baslangic.Value.Date;
        var son = _bitis.Value.Date;
        if (bas > son)
        {
            XtraMessageBox.Show("Başlangıç tarihi bitişten sonra olamaz.");
            return;
        }

        _yukleniyor = true;
        _raporHazir = false;
        _yenile.Enabled = _pdf.Enabled = _excel.Enabled = false;
        _baslangic.Enabled = _bitis.Enabled = false;
        _bilgi.Text = "Rapor hazırlanıyor...";
        _grid.DataSource = null;

        try
        {
            var arizaTask = ArizaApiClient.ListeleAsync(_oturum);
            var puanTask = YonetimApiClient.ListeleAsync<RaporDegerlendirmeKaydi>(_oturum, "api/degerlendirme");
            var personelTask = YonetimApiClient.ListeleAsync<PersonelKaydi>(_oturum, "api/personel");
            await Task.WhenAll(arizaTask, puanTask, personelTask);
            if (IsDisposed || Disposing) return;

            var arizalar = (await arizaTask)
                .Where(a => Yerel(a.OlusturmaTarihi).Date >= bas &&
                            Yerel(a.OlusturmaTarihi).Date <= son)
                .ToList();
            var idler = arizalar.Select(a => a.Id).ToHashSet();
            var puanlar = (await puanTask)
                .Where(a => idler.Contains(a.ArizaId) && a.Puan >= 1 && a.Puan <= 5)
                .ToList();
            var personeller = await personelTask;
            var satirlar = new List<RaporSatiri>();
            var toplam = arizalar.Count;
            var acik = arizalar.Count(AcikMi);
            var cozulmus = arizalar.Count(CozulmusMu);
            var iptal = arizalar.Count(a => a.Durum == ArizaDurumu.IptalEdildi);
            var oran = toplam - iptal == 0 ? "—" : $"%{100.0 * cozulmus / (toplam - iptal):0.0}";
            var memnuniyet = puanlar.Count == 0 ? "—" : $"{puanlar.Average(a => a.Puan):0.0}/5";

            _toplam.Text = toplam.ToString();
            _acik.Text = acik.ToString();
            _cozum.Text = cozulmus.ToString();
            _memnuniyet.Text = memnuniyet;

            satirlar.Add(new("Genel", "Rapor dönemi", null, null, null, null,
                $"{bas:dd.MM.yyyy} – {son:dd.MM.yyyy} | Oluşturulma tarihine göre"));
            satirlar.Add(Grupla("Genel", "Tüm arızalar", arizalar));
            satirlar.Add(new("Genel", "Çözülme oranı", null, null, null, null,
                $"{oran} (iptaller hariç)"));
            satirlar.Add(new("Genel", "Acil açık arızalar", arizalar.Count(a => AcikMi(a) && a.Oncelik == Oncelik.Acil),
                null, null, null, ""));
            satirlar.Add(new("Genel", "Memnuniyet", puanlar.Count, null, null, null,
                $"{memnuniyet} | Değerlendirme sayısı: {puanlar.Count}"));

            foreach (var g in arizalar.GroupBy(a => a.Kategori).OrderByDescending(g => g.Count()).ThenBy(g => g.Key))
                satirlar.Add(Grupla("Kategori", g.Key, g));

            foreach (var g in arizalar.GroupBy(a => $"{a.Blok}-{a.OdaNumarasi}").OrderByDescending(g => g.Count()).ThenBy(g => g.Key))
                satirlar.Add(Grupla("Oda", g.Key, g));

            foreach (var p in personeller.Where(p => p.AktifMi)
                         .OrderByDescending(p => p.AktifGorevSayisi).ThenBy(p => p.Ad).ThenBy(p => p.Id))
                satirlar.Add(new("Personel (güncel)", $"{p.Ad} {p.Soyad} (#{p.Id})",
                    null, p.AktifGorevSayisi, null, null,
                    $"{p.UzmanlikAlani} | {(p.MusaitMi ? "Müsait" : "Müsait değil")} | Tüm tarihler"));

            for (int puan = 5; puan >= 1; puan--)
            {
                int adet = puanlar.Count(a => a.Puan == puan);
                satirlar.Add(new("Değerlendirme", $"{puan} yıldız", adet, null, null, null,
                    puanlar.Count == 0 ? "Değerlendirme yok" : $"%{100.0 * adet / puanlar.Count:0.0}"));
            }

            _grid.DataSource = satirlar;
            _bilgi.Text = $"{bas:dd.MM.yyyy} – {son:dd.MM.yyyy} | Çözüm süresi: {OrtalamaSure(arizalar)}\n" +
                          "Personel iş yükü güncel ve tüm tarihler içindir; değerlendirmeler seçilen arızalara aittir.";
            _raporHazir = true;
        }
        catch
        {
            if (!IsDisposed && !Disposing)
            {
                _toplam.Text = _acik.Text = _cozum.Text = _memnuniyet.Text = "—";
                _bilgi.Text = "Rapor yüklenemedi.";
                XtraMessageBox.Show("Rapor verileri alınamadı. API bağlantısını ve yönetici oturumunu kontrol edin.");
            }
        }
        finally
        {
            _yukleniyor = false;
            if (!IsDisposed && !Disposing)
            {
                _yenile.Enabled = _baslangic.Enabled = _bitis.Enabled = true;
                _pdf.Enabled = _excel.Enabled = _raporHazir;
            }
        }
    }

    private void DisaAktar(bool pdf)
    {
        if (!_raporHazir || _yukleniyor) return;
        using var dosya = new SaveFileDialog
        {
            Filter = pdf ? "PDF belgesi (*.pdf)|*.pdf" : "Excel çalışma kitabı (*.xlsx)|*.xlsx",
            DefaultExt = pdf ? "pdf" : "xlsx",
            AddExtension = true,
            FileName = $"YurtDestek_Rapor_{_baslangic.Value:yyyyMMdd}_{_bitis.Value:yyyyMMdd}"
        };
        if (dosya.ShowDialog(this) != DialogResult.OK) return;
        string gecici = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(),
            "YurtDestek-" + Guid.NewGuid().ToString("N") + (pdf ? ".pdf" : ".xlsx"));
        try
        {
            if (pdf) _grid.ExportToPdf(gecici);
            else _grid.ExportToXlsx(gecici);

            if (!System.IO.File.Exists(gecici) || new System.IO.FileInfo(gecici).Length == 0)
                throw new InvalidOperationException("Dışa aktarım dosyası oluşturulamadı.");

            System.IO.File.Copy(gecici, dosya.FileName, true);
            XtraMessageBox.Show("Rapor başarıyla kaydedildi.");
        }
        catch
        {
            XtraMessageBox.Show("Rapor kaydedilemedi. DevExpress yazdırma bileşenini, dosyayı ve yazma iznini kontrol edin.");
        }
        finally
        {
            try { System.IO.File.Delete(gecici); } catch { }
        }
    }
}