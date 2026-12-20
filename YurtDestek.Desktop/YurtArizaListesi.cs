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
    private readonly SimpleButton _onceki = new() { Text = "‹ Önceki", Width = 115, Height = 36 };
    private readonly SimpleButton _sonraki = new() { Text = "Sonraki ›", Width = 115, Height = 36 };
    private readonly SimpleButton _yenile = new() { Text = "Yenile", Width = 105, Height = 36 };
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 45000 };
    private CancellationTokenSource? _istek;
    private bool _yukleniyor, _islem, _filtreHazir;
    private int _sayfa = 0;
    private const int SayfaBoyutu = 50;

    public sealed record Satir(int Id, string Oda, string Ogrenci, string Baslik, string Kategori, string Durum, string Oncelik, string Personel, DateTime Tarih, string Detay, string Islem);

    internal YurtArizaListesi(OturumBilgisi oturum, bool yonetici, bool genel = false)
    {
        _oturum = oturum; _yonetici = yonetici;
        Text = genel ? "Genel bakış" : yonetici ? "Arıza yönetimi" : "Arızalarım";
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, Padding = new Padding(22) };
        foreach (int h in new[] { 64, 112, 95, 34 }) root.RowStyles.Add(new RowStyle(SizeType.Absolute, h));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        Controls.Add(root);
        var ust = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
        ust.RowStyles.Add(new RowStyle(SizeType.Absolute, 38)); ust.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        ust.Controls.Add(YurtTema.Baslik(Text, 23), 0, 0);
        ust.Controls.Add(YurtTema.Baslik("Hoş geldiniz, " + oturum.AdSoyad, 11, true), 0, 1);
        root.Controls.Add(ust, 0, 0);

        var kartlar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1 };
        foreach (var _ in _kart) kartlar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        kartlar.Controls.Add(YurtTema.OzetKart("Toplam arıza", _kart[0], Color.DarkBlue), 0, 0);
        kartlar.Controls.Add(YurtTema.OzetKart("Açık arıza", _kart[1], Color.DarkOrange), 1, 0);
        kartlar.Controls.Add(YurtTema.OzetKart("Çözülmüş / kapalı", _kart[2], Color.SeaGreen), 2, 0);
        kartlar.Controls.Add(YurtTema.OzetKart("Acil açık", _kart[3], Color.Firebrick), 3, 0);
        root.Controls.Add(kartlar, 0, 1);

        var filters = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true, AutoScroll = true, Padding = new Padding(0, 4, 0, 0) };
        _ara.Width = 220; _ara.Properties.MaxLength = 200; _ara.Properties.NullValuePrompt = "Arıza, numara veya oda ara";
        _ara.Properties.AutoHeight = false; _ara.Height = 36; _ara.Margin = new Padding(3, 13, 3, 3);
        filters.Controls.Add(_ara);
        Doldur(_durum, new[] { "Tüm durumlar", "Açık", "İşlemde", "Çözüldü / kapalı", "Acil açık", "48 saati aşan açık", "İptal edildi" });
        Doldur(_oncelik, new[] { "Tüm öncelikler", "Düşük", "Normal", "Yüksek", "Acil" });
        Doldur(_kategori, new[] { "Tüm kategoriler" }); Doldur(_blok, new[] { "Tüm bloklar" }); Doldur(_personel, new[] { "Tüm personeller" });
        Doldur(_sirala, new[] { "No: artan", "No: azalan", "En yeni", "En eski" });
        foreach (var c in new[] { _durum, _kategori, _oncelik, _sirala }) filters.Controls.Add(c);
        if (yonetici) { filters.Controls.Add(_blok); filters.Controls.Add(_personel); }
        _yenile.Margin = new Padding(3, 10, 3, 3); filters.Controls.Add(_yenile);
        var temiz = new SimpleButton { Text = "Filtreyi temizle", Width = 144, Height = 36, Margin = new Padding(3, 10, 3, 3) };
        temiz.Click += (_, _) => { _ara.Text = ""; foreach (var c in new[] { _durum, _kategori, _oncelik, _blok, _personel, _sirala }) c.SelectedIndex = 0; };
        filters.Controls.Add(temiz);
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
        _yenile.Click += async (_, _) => await Yukle(true);
        _ara.EditValueChanged += (_, _) => FiltreDegisti();
        foreach (var c in new[] { _durum, _kategori, _oncelik, _blok, _personel, _sirala }) c.SelectedIndexChanged += (_, _) => FiltreDegisti();
        if (genel) { _durum.SelectedIndex = 1; _sirala.SelectedIndex = 2; }
        _filtreHazir = true;
        Shown += async (_, _) => { await Yukle(true); if (!IsDisposed) _timer.Start(); };
        _timer.Tick += async (_, _) => { if (Visible && !_islem && YurtTema.OtomatikYenile) await Yukle(false); };
        Disposed += (_, _) => { _istek?.Cancel(); _timer.Dispose(); };
    }

    private static System.Windows.Forms.ComboBox Secim() => new() { Width = 158, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(3, 15, 3, 3) };
    private static void Doldur(System.Windows.Forms.ComboBox c, IEnumerable<string> secenekler)
    {
        string once = c.Text; c.Items.Clear(); c.Items.AddRange(secenekler.Distinct().Cast<object>().ToArray());
        c.SelectedIndex = c.Items.Contains(once) ? c.Items.IndexOf(once) : 0;
    }
    private void FiltreDegisti()
    {
        if (!_filtreHazir) return;
        _sayfa = 0;
        _ = Yukle(false, true);
    }
    internal override async void SayfaYenidenAcildi() => await Yukle(true);
    internal async Task Yukle(bool mesaj, bool gecikmeli = false)
    {
        if (IsDisposed || (_yukleniyor && !mesaj && !gecikmeli)) return;
        _istek?.Cancel();
        using var istek = new CancellationTokenSource();
        _istek = istek;
        _yukleniyor = true; _yenile.Enabled = false;
        _onceki.Enabled = _sonraki.Enabled = false;
        try
        {
            if (gecikmeli) await Task.Delay(280, istek.Token);
            string Sec(System.Windows.Forms.ComboBox c) => c.SelectedIndex > 0 ? c.Text : "";
            var veri = await ArizaApiClient.SayfaAsync(_oturum, _sayfa, _durum.SelectedIndex,
                _oncelik.SelectedIndex, _sirala.SelectedIndex, Sec(_kategori), Sec(_blok), Sec(_personel),
                _ara.Text.Trim(), istek.Token);
            if (IsDisposed || istek.IsCancellationRequested) return;
            _sayfa = veri.Sayfa;
            _kart[0].Text = veri.Toplam.ToString(); _kart[1].Text = veri.Acik.ToString();
            _kart[2].Text = veri.Cozulmus.ToString(); _kart[3].Text = veri.AcilAcik.ToString();
            _filtreHazir = false;
            Doldur(_kategori, new[] { "Tüm kategoriler" }.Concat(veri.Kategoriler));
            Doldur(_blok, new[] { "Tüm bloklar" }.Concat(veri.Bloklar));
            Doldur(_personel, new[] { "Tüm personeller" }.Concat(veri.Personeller));
            _filtreHazir = true;
            _grid.DataSource = veri.Kayitlar.Select(x => new Satir(x.Id, x.Blok + "-" + x.OdaNumarasi,
                x.OgrenciAdSoyad, x.Baslik, x.Kategori, YurtTema.DurumMetni(x.Durum),
                YurtTema.OncelikMetni(x.Oncelik), x.PersonelAdSoyad ?? "Atanmadı",
                x.OlusturmaTarihi.ToLocalTime(), "Detay ›", _yonetici ? "Yönet ›" : "İşlemler ›")).ToList();
            int sayfaAdet = Math.Max(1, (veri.FiltreliToplam + SayfaBoyutu - 1) / SayfaBoyutu);
            _sayfaBilgi.Text = $"Sayfa {_sayfa+1}/{sayfaAdet}  ·  {veri.FiltreliToplam} kayıt";
            _onceki.Enabled = _sayfa > 0; _sonraki.Enabled = _sayfa + 1 < sayfaAdet;
            _bilgi.Text = $"Son güncelleme: {DateTime.Now:HH:mm}  ·  48 saati aşan açık arıza: {veri.Gecikmis}";
        }
        catch (OperationCanceledException) when (istek.IsCancellationRequested) { }
        catch { if (!IsDisposed && !istek.IsCancellationRequested) { _bilgi.Text = "Bağlantı kurulamadı. Yenile ile tekrar deneyin."; if (mesaj) XtraMessageBox.Show("Arızalar yüklenemedi."); } }
        finally
        {
            if (ReferenceEquals(_istek, istek))
            {
                _istek = null; _yukleniyor = false;
                if (!IsDisposed) _yenile.Enabled = true;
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
