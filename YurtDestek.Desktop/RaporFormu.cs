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

public class RaporFormu : YurtFormu
{
    private readonly OturumBilgisi _oturum;
    private readonly DateTimePicker _baslangic = new();
    private readonly DateTimePicker _bitis = new();
    private readonly Label _toplam = new(), _acik = new(), _cozum = new(), _memnuniyet = new();
    private readonly Label _bilgi = new(), _aciklama = new();
    private readonly SimpleButton _yenile = new YdButon() { Text = "Raporu getir" };
    private readonly SimpleButton _pdf = new YdButon() { Text = "PDF aktar" };
    private readonly SimpleButton _excel = new YdButon() { Text = "Excel aktar" };
    private readonly Dictionary<string, GridControl> _tablolar = new();
    private readonly Dictionary<string, SimpleButton> _sekmeButonlari = new();
    private readonly Panel _tabloAlani = new() { Dock = DockStyle.Fill };
    private readonly TableLayoutPanel _grafikAlan = new() { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3, AutoScroll = true, Visible = false };
    private readonly OzetGrafik _kategoriGrafik = new("Kategori dağılımı","halka");
    private readonly OzetGrafik _durumGrafik = new("Arıza durumları","halka");
    private readonly OzetGrafik _blokGrafik = new("Bloklar · ilk 8","cubuk");
    private readonly OzetGrafik _oncelikGrafik = new("Öncelik seviyeleri","cubuk");
    private readonly OzetGrafik _puanGrafik = new("Memnuniyet puanları","cubuk");
    private readonly YurtGrafik _ayGrafik = new("Aylık: bildirilen / çözülmüş", true);
    private readonly Dictionary<string, string> _aciklamalar = new()
    {
        ["Genel"] = "Dönem özeti: çözülme, acil arızalar, süre ve memnuniyet.",
        ["Grafikler"] = "Aylık grafikte mavi bildirilenleri, yeşil çözülenleri gösterir. Altı grafik için aşağı kaydırın.",
        ["Kategori"] = "En çok arıza bildirilen kategoriler ve çözüm süreleri.",
        ["Blok"] = "Bloklara göre arıza yoğunluğu.",
        ["Oda"] = "Odalara göre arıza yoğunluğu. Oda numarasıyla arayabilirsiniz.",
        ["Personel"] = "Güncel aktif iş yükü (tüm tarihler); çözüm performansı sıralaması değildir.",
        ["Memnuniyet"] = "Kategoriye göre toplu yıldız dağılımı. Tek tek öğrenciler listelenmez.",
        ["Aylık"] = "Arızanın oluşturulduğu aya göre sayılar; durumlar güncel durumu gösterir."
    };
    private string _secili = "Genel";
    private bool _yukleniyor, _raporHazir;

    public RaporFormu(OturumBilgisi oturum)
    {
        _oturum = oturum;
        Text = "YurtDestek | Raporlar ve istatistik";
        ClientSize = new Size(1150, 730);
        var govde = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 7,
            Padding = new Padding(20)
        };
        foreach (int h in new[] { 55, 70, 114, 38, 70, 40 })
            govde.RowStyles.Add(new RowStyle(SizeType.Absolute, h));
        govde.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(govde);
        govde.Controls.Add(YurtTema.Baslik("Raporlar ve istatistik", 23), 0, 0);

        var arac = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, AutoScroll = true };
        _baslangic.Format = _bitis.Format = DateTimePickerFormat.Short;
        _baslangic.Width = _bitis.Width = 154;
        _baslangic.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        _bitis.Value = DateTime.Today;
        arac.Controls.Add(new Label { Text = "Başlangıç", Font = new Font("Segoe UI", 12, FontStyle.Bold), AutoSize = true, Margin = new Padding(3, 10, 3, 0) });
        arac.Controls.Add(new Alan7(_baslangic,178,""));
        arac.Controls.Add(new Label { Text = "Bitiş", Font = new Font("Segoe UI", 12, FontStyle.Bold), AutoSize = true, Margin = new Padding(8, 10, 3, 0) });
        arac.Controls.Add(new Alan7(_bitis,178,""));
        foreach (var b in new[] { _yenile, _pdf, _excel })
        {
            b.Size = new Size(146, 44);
            arac.Controls.Add(b);
        }
        var bul=new TextEdit{AccessibleName="Raporda ara"};bul.Properties.NullValuePrompt="Raporda ara";
        var cerceve=new Alan7(bul,265,"\uE721"){Name="raporAra"};
        bul.EditValueChanged+=(_,_)=>{if(_tablolar.TryGetValue(_secili,out var grid)&&grid.MainView is GridView v)v.ApplyFindFilter(bul.Text);};
        arac.Controls.Add(cerceve);govde.Controls.Add(arac, 0, 1);
        _arama=bul;_aramaAlani=cerceve;
        void AracBoyutu(){
            int w=arac.Width;
            if(w<400)return;
            int h=w<(_secili is "Genel" or "Grafikler"?1060:1330)?110:62;
            if(govde.RowStyles[1].Height!=h)govde.RowStyles[1].Height=h;
        }
        arac.WrapContents=true;arac.SizeChanged+=(_,_)=>AracBoyutu();cerceve.VisibleChanged+=(_,_)=>AracBoyutu();

        var kartlar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1 };
        kartlar.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        for (int i = 0; i < 4; i++) kartlar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        kartlar.Controls.Add(YurtTema.OzetKart("Toplam arıza", _toplam, Color.DarkBlue), 0, 0);
        kartlar.Controls.Add(YurtTema.OzetKart("Açık arıza", _acik, Color.DarkOrange), 1, 0);
        kartlar.Controls.Add(YurtTema.OzetKart("Çözülmüş / kapalı", _cozum, Color.SeaGreen), 2, 0);
        kartlar.Controls.Add(YurtTema.OzetKart("Memnuniyet", _memnuniyet, Color.DarkBlue), 3, 0);
        govde.Controls.Add(kartlar, 0, 2);
        _bilgi.Font = new Font("Segoe UI", 12); _bilgi.Dock = DockStyle.Fill; _bilgi.Tag = YurtTema.Soluk;
        _bilgi.Text = "Rapor hazırlanıyor...";
        govde.Controls.Add(_bilgi, 0, 3);

        var sekmeler = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, AutoScroll = true };
        foreach (var ad in _aciklamalar.Keys)
        {
            var b = new YdButon { Text = ad, Width = ad == "Memnuniyet" ? 135 : 100, Height = 38 };
            b.Click += (_, _) => SekmeGoster(ad);
            _sekmeButonlari.Add(ad, b);
            sekmeler.Controls.Add(b);
        }
        govde.Controls.Add(sekmeler, 0, 4);
        _aciklama.Dock = DockStyle.Fill;
        _aciklama.Font = new Font("Segoe UI", 10);
        govde.Controls.Add(_aciklama, 0, 5);
        govde.Controls.Add(_tabloAlani, 0, 6);

        Tablo("Genel", ("Kalem", "Gösterge", 235), ("Bilgi", "Sonuç", 400));
        foreach (var ad in new[] { "Kategori", "Blok", "Oda", "Aylık" })
            Tablo(ad, ("Kalem", ad == "Aylık" ? "Ay" : ad, 190),
                ("Toplam", "Toplam", 85), ("Acik", "Açık", 75),
                ("Cozulmus", "Çözülmüş", 100), ("Iptal", "İptal", 70),
                ("Bilgi", "Ortalama çözüm süresi", 260));
        Tablo("Personel", ("Ad", "Personel", 220), ("Uzmanlik", "Uzmanlık", 220),
            ("Musaitlik", "Müsaitlik", 150), ("Gorev", "Aktif görev", 125));
        Tablo("Memnuniyet", ("Kategori", "Kategori", 180), ("Adet", "Puan sayısı", 110),
            ("Ortalama", "Ort. / 5", 100), ("Bes", "5 ★", 65), ("Dort", "4 ★", 65),
            ("Uc", "3 ★", 65), ("Iki", "2 ★", 65), ("Bir", "1 ★", 65));
        _grafikAlan.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        _grafikAlan.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        for(int i=0;i<3;i++)_grafikAlan.RowStyles.Add(new RowStyle(SizeType.Absolute,316));
        _grafikAlan.AutoScrollMinSize=new Size(702,950);
        _grafikAlan.Controls.Add(_durumGrafik,0,1);_grafikAlan.Controls.Add(_blokGrafik,1,1);
        _grafikAlan.Controls.Add(_oncelikGrafik,0,2);_grafikAlan.Controls.Add(_puanGrafik,1,2);
        YdCiz.Yuvarla(_ayGrafik,16);
        _grafikAlan.Controls.Add(_kategoriGrafik, 0, 0);
        _grafikAlan.Controls.Add(_ayGrafik, 1, 0);
        _kategoriGrafik.MinimumSize = _ayGrafik.MinimumSize = new Size(336, 290);
        _tabloAlani.Controls.Add(_grafikAlan);
        SekmeGoster("Genel");
        _yenile.Click += async (_, _) => await YukleAsync();
        _baslangic.ValueChanged += (_, _) => RaporGecersiz();
        _bitis.ValueChanged += (_, _) => RaporGecersiz();
        _pdf.Click += (_, _) => DisaAktar(true);
        _excel.Click += (_, _) => DisaAktar(false);
        _pdf.Enabled = _excel.Enabled = false;
        Shown += async (_, _) => await YukleAsync();
    }

    private void Tablo(string ad, params (string Alan, string Baslik, int Genislik)[] sutunlar)
    {
        var grid = new GridControl { Dock = DockStyle.Fill, Visible = false };
        var view = new GridView(grid);
        grid.MainView = view;
        view.OptionsBehavior.Editable = false;
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsView.ColumnAutoWidth = false;
        foreach (var s in sutunlar)
            view.Columns.AddVisible(s.Alan, s.Baslik).Width = s.Genislik;
        YurtTablo.Uyarla(grid, view, false);
        _tabloAlani.Controls.Add(grid);
        _tablolar.Add(ad, grid);
    }

    private readonly TextEdit _arama;private readonly Control _aramaAlani;
    private void SekmeGoster(string ad)
    {
        _arama.Text="";_secili=ad;_aramaAlani.Visible=ad is not ("Genel" or "Grafikler");
        foreach (var t in _tablolar) t.Value.Visible = t.Key == ad;
        foreach (var b in _sekmeButonlari)
            b.Value.Tag = b.Key == ad ? YurtTema.AnaButon : null;
        _grafikAlan.Visible = ad == "Grafikler";
        if (ad == "Grafikler") { _grafikAlan.BringToFront(); _kategoriGrafik.Invalidate(); _ayGrafik.Invalidate(); }
        else _tablolar[ad].BringToFront();
        _aciklama.Text = _aciklamalar[ad] + (ad == "Grafikler" ? "" : "  |  PDF / Excel: seçili bölüm");
        _pdf.Enabled = _excel.Enabled = _raporHazir && ad != "Grafikler";
        if (IsHandleCreated) YurtTema.Uygula(this);
    }

    private void RaporGecersiz()
    {
        _raporHazir = false;
        _pdf.Enabled = _excel.Enabled = false;
        _bilgi.Text = "Tarih aralığı değişti. Raporu getir düğmesine basın.";
        _toplam.Text = _acik.Text = _cozum.Text = _memnuniyet.Text = "—";
        foreach (var grid in _tablolar.Values) grid.DataSource = null;
        foreach(var g in new[]{_kategoriGrafik,_durumGrafik,_blokGrafik,_oncelikGrafik,_puanGrafik})g.Veri(Array.Empty<(string,int)>());
        _ayGrafik.Veri(Array.Empty<(string,int,int)>());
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

    public record PuanSatiri(string Kategori, int Adet, string Ortalama, int Bes, int Dort, int Uc, int Iki, int Bir);

    private static PuanSatiri PuanOzeti(string kategori, IEnumerable<RaporDegerlendirmeKaydi> kaynak)
    {
        var p = kaynak.ToList();
        return new(kategori, p.Count, p.Count == 0 ? "—" : p.Average(a => a.Puan).ToString("0.00"),
            p.Count(a => a.Puan == 5), p.Count(a => a.Puan == 4), p.Count(a => a.Puan == 3),
            p.Count(a => a.Puan == 2), p.Count(a => a.Puan == 1));
    }

    internal override async void SayfaYenidenAcildi(){if(!_yukleniyor)await YukleAsync();}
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
        RaporGecersiz();
        _yenile.Enabled = _baslangic.Enabled = _bitis.Enabled = false;
        _bilgi.Text = "Rapor hazırlanıyor...";
        try
        {
            var arizaTask = ArizaApiClient.ListeleAsync(_oturum);
            var puanTask = YonetimApiClient.ListeleAsync<RaporDegerlendirmeKaydi>(_oturum, "api/degerlendirme");
            var personelTask = YonetimApiClient.ListeleAsync<PersonelKaydi>(_oturum, "api/personel");
            await Task.WhenAll(arizaTask, puanTask, personelTask);
            if (IsDisposed || Disposing) return;

            var arizalar = (await arizaTask)
                .Where(a => Yerel(a.OlusturmaTarihi).Date >= bas && Yerel(a.OlusturmaTarihi).Date <= son)
                .ToList();
            var kategoriler = arizalar.ToDictionary(a => a.Id, a => a.Kategori);
            var puanlar = (await puanTask)
                .Where(a => kategoriler.ContainsKey(a.ArizaId) && a.Puan >= 1 && a.Puan <= 5).ToList();
            var personeller = await personelTask;
            int toplam = arizalar.Count, acik = arizalar.Count(AcikMi), cozum = arizalar.Count(CozulmusMu);
            int iptal = arizalar.Count(a => a.Durum == ArizaDurumu.IptalEdildi);
            string oran = toplam == iptal ? "—" : $"%{100.0 * cozum / (toplam - iptal):0.0}";
            string mem = puanlar.Count == 0 ? "—" : $"{puanlar.Average(a => a.Puan):0.0}/5";
            _toplam.Text = toplam.ToString(); _acik.Text = acik.ToString();
            _cozum.Text = cozum.ToString(); _memnuniyet.Text = mem;
            _tablolar["Genel"].DataSource = new[]
            {
                new { Kalem = "Rapor dönemi", Bilgi = $"{bas:dd.MM.yyyy} – {son:dd.MM.yyyy} (arıza oluşturma tarihi)" },
                new { Kalem = "Toplam arıza", Bilgi = toplam.ToString() },
                new { Kalem = "Açık arıza", Bilgi = acik.ToString() },
                new { Kalem = "Çözülmüş / kapalı", Bilgi = cozum.ToString() },
                new { Kalem = "İptal edilen", Bilgi = iptal.ToString() },
                new { Kalem = "Çözülme oranı", Bilgi = $"{oran} (iptaller hariç)" },
                new { Kalem = "Acil açık arızalar", Bilgi = arizalar.Count(a => AcikMi(a) && a.Oncelik == Oncelik.Acil).ToString() },
                new { Kalem = "Ortalama çözüm süresi", Bilgi = OrtalamaSure(arizalar) },
                new { Kalem = "Memnuniyet", Bilgi = $"{mem} · {puanlar.Count} değerlendirme" }
            }.ToList();

            void Dagilim(string ad, Func<ArizaApiKaydi, string> anahtar, bool kronolojik = false)
            {
                var gruplar = arizalar.GroupBy(anahtar);
                var sirali = kronolojik ? gruplar.OrderBy(g => g.Key) :
                    gruplar.OrderByDescending(g => g.Count()).ThenBy(g => g.Key);
                _tablolar[ad].DataSource = sirali.Select(g => Grupla(ad, g.Key, g)).ToList();
            }
            Dagilim("Kategori", a => a.Kategori);
            Dagilim("Blok", a => a.Blok);
            Dagilim("Oda", a => $"{a.Blok}-{a.OdaNumarasi}");
            Dagilim("Aylık", a => Yerel(a.OlusturmaTarihi).ToString("yyyy-MM"), true);
            _kategoriGrafik.Veri(arizalar.GroupBy(x=>x.Kategori).Select(g=>(g.Key,g.Count())));
            _durumGrafik.Veri(arizalar.GroupBy(x=>x.Durum).Select(g=>(YurtTema.DurumMetni(g.Key),g.Count())));
            _blokGrafik.Veri(arizalar.GroupBy(x=>x.Blok).OrderByDescending(g=>g.Count()).Take(8).Select(g=>(g.Key,g.Count())),toplam);
            _oncelikGrafik.Veri(arizalar.GroupBy(x=>x.Oncelik).OrderByDescending(g=>g.Key).Select(g=>(YurtTema.OncelikMetni(g.Key),g.Count())));
            _puanGrafik.Veri(Enumerable.Range(1,5).Reverse().Select(i=>($"{i} yıldız",puanlar.Count(x=>x.Puan==i))));
            _ayGrafik.Veri(arizalar.GroupBy(a => Yerel(a.OlusturmaTarihi).ToString("yyyy-MM")).OrderBy(g => g.Key).TakeLast(6).Select(g => (g.Key, g.Count(), g.Count(CozulmusMu))));

            _tablolar["Personel"].DataSource = personeller.Where(p => p.AktifMi)
                .OrderByDescending(p => p.AktifGorevSayisi).ThenBy(p => p.Ad).ThenBy(p => p.Id)
                .Select(p => new { Ad = $"{p.Ad} {p.Soyad} (#{p.Id})", Uzmanlik = p.UzmanlikAlani,
                    Musaitlik = p.MusaitMi ? "Müsait" : "Müsait değil", Gorev = p.AktifGorevSayisi }).ToList();

            var memnuniyet = new List<PuanSatiri> { PuanOzeti("Tüm kategoriler", puanlar) };
            var puanGruplari = puanlar.ToLookup(p => kategoriler[p.ArizaId]);
            foreach (var kategori in kategoriler.Values.Distinct().OrderBy(k => k))
                memnuniyet.Add(PuanOzeti(kategori, puanGruplari[kategori]));
            _tablolar["Memnuniyet"].DataSource = memnuniyet;

            _bilgi.Text = $"{bas:dd.MM.yyyy} – {son:dd.MM.yyyy} · {puanlar.Count} değerlendirme · Çözülme: {oran}";
            _raporHazir = true;
        }
        catch
        {
            if (!IsDisposed && !Disposing)
            {
                RaporGecersiz();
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
                _pdf.Enabled = _excel.Enabled = _raporHazir && _secili != "Grafikler";
            }
        }
    }

    private void DisaAktar(bool pdf)
    {
        if (!_raporHazir || _yukleniyor || _secili == "Grafikler") return;
        using var dosya = new SaveFileDialog
        {
            Filter = pdf ? "PDF belgesi (*.pdf)|*.pdf" : "Excel çalışma kitabı (*.xlsx)|*.xlsx",
            DefaultExt = pdf ? "pdf" : "xlsx",
            AddExtension = true,
            FileName = $"YurtDestek_{_secili}_{_baslangic.Value:yyyyMMdd}_{_bitis.Value:yyyyMMdd}"
        };
        if (dosya.ShowDialog(this) != DialogResult.OK) return;
        string gecici = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(),
            "YurtDestek-" + Guid.NewGuid().ToString("N") + (pdf ? ".pdf" : ".xlsx"));
        try
        {
            var grid = _tablolar[_secili];
            if (pdf) grid.ExportToPdf(gecici);
            else grid.ExportToXlsx(gecici);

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
