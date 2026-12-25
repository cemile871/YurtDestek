using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Threading;
using System.Drawing;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using YurtDestek.Core.Enums;

namespace YurtDestek.Desktop;

internal sealed class YurtArizaListesi : YurtFormu
{
    private readonly OturumBilgisi _oturum;
    private readonly bool _yonetici;
    private readonly GridControl _grid = new();
    private readonly GridView _view;
    private readonly Label[] _kart = Enumerable.Range(0, 4).Select(_ => new Label()).ToArray();
    private readonly Label _bilgi = YurtTema.Baslik("", 11, true);
    private readonly Label _sayfaBilgi = YurtTema.Baslik("", 11, true);
    private readonly TextEdit _ara = new();
    private readonly System.Windows.Forms.ComboBox _kategori = Secim(), _durum = Secim(), _oncelik = Secim(), _blok = Secim(), _personel = Secim(), _sirala = Secim();
    private readonly SimpleButton _onceki = new YdButon() { Text = "‹ Önceki", Width = 115, Height = 36 };
    private readonly SimpleButton _sonraki = new YdButon() { Text = "Sonraki ›", Width = 115, Height = 36 };
    private readonly string _kapsam;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = Tercih.Sure };
    private CancellationTokenSource? _istek;
    private bool _yukleniyor, _islem, _filtreHazir;
    private int _sayfa = 0;
    private int SayfaBoyutu = 50;
    private readonly System.Windows.Forms.ComboBox _boyut = Secim();

    public sealed record Satir(int Id, string Oda, string Ogrenci, string Baslik, string Kategori, string Durum, string Oncelik, string Personel, DateTime Tarih, string Detay, string Islem);

    internal YurtArizaListesi(OturumBilgisi oturum, bool yonetici, bool genel = false, string kapsam = "sayfa", string? baslik = null)
    {
        _oturum = oturum; _yonetici = yonetici;
        _kapsam = kapsam;
        Text = genel ? "Genel bakış" : yonetici ? "Arıza yönetimi" : "Arızalarım";
        if(baslik != null) {
            Text=baslik;
            StartPosition=FormStartPosition.CenterParent;
            ClientSize=new Size(1280,760);
            MinimumSize=new Size(800,520);
            KeyPreview=true;
            KeyDown+=(_,e)=>{if(e.KeyCode==Keys.Escape) Close();};
        }
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, Padding = new Padding(22) };
        foreach (int h in new[] { 78, 112, 112, 34 }) root.RowStyles.Add(new RowStyle(SizeType.Absolute, h));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        Controls.Add(root);
        var ust = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
        ust.RowStyles.Add(new RowStyle(SizeType.Absolute, 46)); ust.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        ust.Controls.Add(YurtTema.Baslik(Text, 20), 0, 0);
        ust.Controls.Add(YurtTema.Baslik(baslik == null ? "Başlık, oda veya takip numarasıyla arayın" : "Tüm tarihler  ·  Listeyi daraltmak için filtreleri kullanın", 11, true), 0, 1);
        root.Controls.Add(ust, 0, 0);

        var kartlar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1 };
        kartlar.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        foreach (var _ in _kart) kartlar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        kartlar.Controls.Add(YurtTema.OzetKart("Toplam arıza", _kart[0], Color.DarkBlue), 0, 0);
        kartlar.Controls.Add(YurtTema.OzetKart("Açık arıza", _kart[1], Color.DarkOrange), 1, 0);
        kartlar.Controls.Add(YurtTema.OzetKart("Çözülmüş / kapalı", _kart[2], Color.SeaGreen), 2, 0);
        kartlar.Controls.Add(YurtTema.OzetKart("Acil açık", _kart[3], Color.Firebrick), 3, 0);
        root.Controls.Add(kartlar, 0, 1);

        var filters = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true, AutoScroll = true, Padding = new Padding(0, 4, 0, 0) };
        _ara.Width = 256; _ara.Properties.MaxLength = 200; _ara.Properties.NullValuePrompt = "Arıza, numara veya oda ara";
        _ara.Properties.AutoHeight = false; _ara.Height = 36; _ara.Margin = new Padding(3, 6, 3, 3);
        filters.Controls.Add(new Alan7(_ara,295,"\uE721"));
        Doldur(_durum, new[] { "Tüm durumlar", "Açık", "İşlemde", "Çözüldü / kapalı", "Acil açık", "48 saati aşan açık", "İptal edildi", "Personel atanmamış", "Bugün gelen", "Bugün çözülen", "Tekrar açılan" });
        Doldur(_oncelik, new[] { "Tüm öncelikler", "Düşük", "Normal", "Yüksek", "Acil" });
        Doldur(_kategori, new[] { "Tüm kategoriler" }); Doldur(_blok, new[] { "Tüm bloklar" }); Doldur(_personel, new[] { "Tüm personeller" });
        Doldur(_sirala, new[] { "No: artan", "No: azalan", "En yeni", "En eski" });
        foreach (var c in new[] { _durum, _kategori, _oncelik, _sirala }) filters.Controls.Add(new Alan7(c,c==_durum?224:202,""));
        if (yonetici) { filters.Controls.Add(new Alan7(_blok,160,"")); filters.Controls.Add(new Alan7(_personel,218,"")); }
        Doldur(_boyut,new[]{"25 kayıt","50 kayıt","100 kayıt"}); _boyut.SelectedIndex=1; filters.Controls.Add(new Alan7(_boyut,141,""));
        _boyut.SelectedIndexChanged+=(_,_)=>{SayfaBoyutu=_boyut.SelectedIndex switch{0=>25,2=>100,_=>50};FiltreDegisti();};
        var temiz = new YdButon { Text = "Filtreyi temizle", Width = 166, Height = 44, Margin = new Padding(3, 2, 3, 2) };
        temiz.Click += (_, _) => { _ara.Text = ""; foreach (var c in new[] { _durum, _kategori, _oncelik, _blok, _personel, _sirala }) c.SelectedIndex = 0; };
        filters.Controls.Add(temiz);
        filters.SizeChanged+=(_,_)=>{
            int w=filters.Width;
            if(w<400)return;
            int cols=w>=1250?5:w>=930?4:3;
            int h=cols==5?112:156;
            if(root.RowStyles[2].Height!=h)root.RowStyles[2].Height=h;
            int unit=(w-16)/cols;
            for(int j=0;j<filters.Controls.Count;j++)filters.Controls[j].Width=unit-6+((cols==5&&j==0)?unit:0);
        };
        root.Controls.Add(filters, 0, 2); root.Controls.Add(_bilgi, 0, 3);
        _grid.Dock = DockStyle.Fill; _view = new GridView(_grid); _grid.MainView = _view;
        _view.OptionsBehavior.Editable = false; _view.OptionsView.ShowGroupPanel = false; _view.OptionsView.ColumnAutoWidth = false;
        _view.OptionsCustomization.AllowSort = false; // sıralama tüm filtrelenmiş listeye uygulanır.
        _view.Columns.AddVisible("Id", "No").Width = 65;
        if (yonetici) { _view.Columns.AddVisible("Oda", "Oda").Width = 95; _view.Columns.AddVisible("Ogrenci", "Öğrenci").Width = 150; }
        _view.Columns.AddVisible("Baslik", "Arıza").Width = 225;
        _view.Columns.AddVisible("Kategori", "Kategori").Width = 165;
        _view.Columns.AddVisible("Durum", "Durum").Width = 155;
        _view.Columns.AddVisible("Oncelik", "Öncelik").Width = 90;
        if (yonetici) _view.Columns.AddVisible("Personel", "Personel").Width = 145;
        var tarih = _view.Columns.AddVisible("Tarih", "Bildirim tarihi"); tarih.Width = 175;
        tarih.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime; tarih.DisplayFormat.FormatString = "dd.MM.yyyy HH:mm";
        _view.Columns.AddVisible("Detay", "Detay").Width = 92; _view.Columns.AddVisible("Islem", "İşlem").Width = 104;
        YurtTablo.Uyarla(_grid, _view, false);
        _view.RowCellClick += async (_, e) =>
        {
            if (e.Button != MouseButtons.Left || e.RowHandle < 0 || _islem || e.Clicks != 1) return;
            if (_view.GetRow(e.RowHandle) is not Satir s) return;
            if (e.Column.FieldName == "Detay") Detay(s.Id);
            if (e.Column.FieldName == "Islem") await Islem(s.Id);
        };
        _grid.KeyDown += async (_, e) =>
        {
            if (e.KeyCode != Keys.Enter || _view.GetFocusedRow() is not Satir s) return;
            e.Handled = true; if (_view.FocusedColumn?.FieldName == "Islem") await Islem(s.Id); else Detay(s.Id);
        };
        root.Controls.Add(_grid, 0, 4);
        var alt = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        _sayfaBilgi.AutoSize = false; _sayfaBilgi.Dock = DockStyle.None; _sayfaBilgi.Size = new Size(270, 42);
        alt.Controls.Add(_sayfaBilgi); alt.Controls.Add(_onceki); alt.Controls.Add(_sonraki); root.Controls.Add(alt, 0, 5);
        _onceki.Click += (_, _) => { if (_sayfa > 0) _sayfa--; _ = Yukle(true); };
        _sonraki.Click += (_, _) => { _sayfa++; _ = Yukle(true); };
        _ara.EditValueChanged += (_, _) => FiltreDegisti();
        foreach (var c in new[] { _durum, _kategori, _oncelik, _blok, _personel, _sirala }) c.SelectedIndexChanged += (_, _) => FiltreDegisti();
        if(baslik!=null) _sirala.SelectedIndex=2;
        if (genel) { _durum.SelectedIndex = 1; _sirala.SelectedIndex = 2; }
        _filtreHazir = true;
        Shown += async (_, _) => { await Yukle(true); if (!IsDisposed) { _timer.Interval=Tercih.Sure; _timer.Start(); } };
        _timer.Tick += async (_, _) => { _timer.Interval=Tercih.Sure; if (Tercih.Uygun(this) && !_islem) await Yukle(false); };
        Disposed += (_, _) => { _istek?.Cancel(); _timer.Dispose(); };
    }

    private static System.Windows.Forms.ComboBox Secim() => new() { Width = 186, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(3, 7, 3, 3) };
    private static void Doldur(System.Windows.Forms.ComboBox c, IEnumerable<string> secenekler)
    {
        string once = c.Text; c.Items.Clear(); c.Items.AddRange(secenekler.Distinct().Cast<object>().ToArray());
        c.SelectedIndex = c.Items.Contains(once) ? c.Items.IndexOf(once) : 0;
    }
    internal void FiltreAc(int durum)
    {
        _filtreHazir=false;_ara.Text="";foreach(var c in new[]{_kategori,_oncelik,_blok,_personel})c.SelectedIndex=0;
        _sirala.SelectedIndex=2;_durum.SelectedIndex=Math.Clamp(durum,0,_durum.Items.Count-1);
        _filtreHazir=true;_sayfa=0;_ = Yukle(false,true);
    }
    private void FiltreDegisti()
    {
        if (!_filtreHazir) return;
        _sayfa = 0;
        _ = Yukle(false, true);
    }
    internal override async void SayfaYenidenAcildi() { _timer.Interval=Tercih.Sure; await Yukle(true); }
    internal async Task Yukle(bool mesaj, bool gecikmeli = false)
    {
        if (IsDisposed || (_yukleniyor && !mesaj && !gecikmeli)) return;
        _istek?.Cancel();
        using var istek = new CancellationTokenSource();
        _istek = istek;
        _yukleniyor = true;
        if(mesaj || gecikmeli)_onceki.Enabled = _sonraki.Enabled = false;
        try
        {
            if (gecikmeli) await Task.Delay(280, istek.Token);
            string Sec(System.Windows.Forms.ComboBox c) => c.SelectedIndex > 0 ? c.Text : "";
            var veri = await ArizaApiClient.SayfaAsync(_oturum, _sayfa, _durum.SelectedIndex,
                _oncelik.SelectedIndex, _sirala.SelectedIndex, Sec(_kategori), Sec(_blok), Sec(_personel),
                _ara.Text.Trim(), istek.Token,SayfaBoyutu,_kapsam);
            if (IsDisposed || istek.IsCancellationRequested) return;
            if(Ayni(veri,!mesaj && !gecikmeli && !_bilgi.Text.Contains("Bağlantı")))return;
            int ustSatir=_view.TopRowIndex;
            _sayfa = veri.Sayfa;
            _kart[0].Text = veri.Toplam.ToString(); _kart[1].Text = veri.Acik.ToString();
            _kart[2].Text = veri.Cozulmus.ToString(); _kart[3].Text = veri.AcilAcik.ToString();
            _filtreHazir = false;
            Doldur(_kategori, new[] { "Tüm kategoriler" }.Concat(veri.Kategoriler));
            Doldur(_blok, new[] { "Tüm bloklar" }.Concat(veri.Bloklar));
            Doldur(_personel, new[] { "Tüm personeller" }.Concat(veri.Personeller));
            _filtreHazir = true;
            int? secili = (_view.GetFocusedRow() as Satir)?.Id;
            _grid.DataSource = veri.Kayitlar.Select(x => new Satir(x.Id, x.Blok + "-" + x.OdaNumarasi,
                x.OgrenciAdSoyad, x.Baslik, x.Kategori, YurtTema.DurumMetni(x.Durum),
                YurtTema.OncelikMetni(x.Oncelik), x.PersonelAdSoyad ?? "Atanmadı",
                x.OlusturmaTarihi.ToLocalTime(), "Detay ›", _yonetici ? "Yönet ›" : "İşlemler ›")).ToList();
            if(secili.HasValue) { for(int handle=0;handle<_view.DataRowCount;handle++) if(_view.GetRow(handle) is Satir sr && sr.Id==secili.Value){_view.FocusedRowHandle=handle;break;} }
            if(!mesaj && !gecikmeli && ustSatir>=0 && ustSatir<_view.DataRowCount)_view.TopRowIndex=ustSatir;
            int sayfaAdet = Math.Max(1, (veri.FiltreliToplam + SayfaBoyutu - 1) / SayfaBoyutu);
            _sayfaBilgi.Text = $"Sayfa {_sayfa+1}/{sayfaAdet}  ·  {veri.FiltreliToplam} kayıt";
            _onceki.Enabled = _sayfa > 0; _sonraki.Enabled = _sayfa + 1 < sayfaAdet;
            _bilgi.Text = veri.FiltreliToplam==0 ? "Bu seçim için arıza kaydı yok." : $"Son güncelleme: {DateTime.Now:HH:mm}  ·  48 saati aşan açık arıza: {veri.Gecikmis}";
        }
        catch (OperationCanceledException) when (istek.IsCancellationRequested) { }
        catch { if (!IsDisposed && !istek.IsCancellationRequested) { _bilgi.Text = "Bağlantı kurulamadı. Bağlantınızı kontrol edin."; if (mesaj) XtraMessageBox.Show("Arızalar yüklenemedi."); } }
        finally
        {
            if (ReferenceEquals(_istek, istek))
            {
                _istek = null; _yukleniyor = false;
            }
        }
    }
    private void Detay(int id)
    {
        if (_islem) return; _islem = true;
        try { using var f = new ArizaDetayFormu(_oturum, id); f.ShowDialog(FindForm()); }
        finally { _islem = false; }
    }
    private async Task Islem(int id)
    {
        if (_islem) return; _islem = true;
        try
        {
            var a = await ArizaDetayApiClient.ArizaGetirAsync(_oturum, id);
            if (IsDisposed) return;
            using YurtFormu f = _yonetici ? new YoneticiArizaIslemFormu(_oturum, a) : new ArizaIslemFormu(_oturum, a);
            if (f.ShowDialog(FindForm()) == DialogResult.OK) await Yukle(true);
        }
        catch { if (!IsDisposed) XtraMessageBox.Show("Arıza bilgisi alınamadı."); }
        finally { _islem = false; }
    }
}
