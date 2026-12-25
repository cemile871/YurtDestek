using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using System.Drawing;
using System.Windows.Forms;

namespace YurtDestek.Desktop;

public class BildirimFormu : YurtFormu
{
    private readonly OturumBilgisi _oturum;
    internal event Action<int>? SayacDegisti;
    private readonly Label _sayac = new();
    private readonly GridControl _grid = new();
    private readonly GridView _view;
    private readonly Label _konu = YurtTema.Baslik("Bildirim seçin", 16);
    private readonly Label _tarih = YurtTema.Baslik("", 10, true);
    private readonly MemoEdit _mesaj = new();
    private readonly System.Windows.Forms.ComboBox _filtre = new();
    private readonly TableLayoutPanel _govde = new();
    private List<BildirimKaydi> _bildirimler = new();
    private bool _yukleniyor;

    public record BildirimSatiri(int Id, string Durum, string Baslik, DateTime Tarih);

    public BildirimFormu(OturumBilgisi oturum)
    {
        _oturum = oturum;
        Text = "YurtDestek | Bildirimler";
        ClientSize = new Size(1050, 650);
        _govde.Dock = DockStyle.Fill;
        _govde.Padding = new Padding(20);
        _govde.ColumnCount = 1;
        _govde.RowCount = 3;
        _govde.RowStyles.Add(new RowStyle(SizeType.Absolute, 74));
        _govde.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        _govde.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var ust = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
        ust.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        ust.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        ust.Controls.Add(YurtTema.Baslik("Bildirimler", 23), 0, 0);
        _sayac.Dock = DockStyle.Fill;
        _sayac.Tag = YurtTema.Soluk;
        _sayac.Font = new Font("Segoe UI", 12);
        _sayac.Text = "Bildirimler yükleniyor...";
        ust.Controls.Add(_sayac, 0, 1);
        _govde.Controls.Add(ust, 0, 0);

        var arac = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, WrapContents = false };
        _filtre.DropDownStyle = ComboBoxStyle.DropDownList;
        _filtre.Width = 150;
        _filtre.Items.AddRange(new object[] { "Tüm bildirimler", "Okunmamış", "Okunmuş" });
        _filtre.SelectedIndex = 0;
        _filtre.SelectedIndexChanged += (_, _) => ListeyiGoster();
        arac.Controls.Add(new Alan7(_filtre,202,""));
        arac.Controls.Add(Buton("Yenile", YukleAsync));
        arac.Controls.Add(Buton("Okundu işaretle", async () =>
        {
            var b = Secili();
            if (b == null || b.OkunduMu) return;
            await BildirimApiClient.OkunduAsync(_oturum, b.Id);
            await YukleAsync();
        }));
        arac.Controls.Add(Buton("Tümü okundu", async () =>
        {
            if (!_bildirimler.Any(x => !x.OkunduMu)) return;
            await BildirimApiClient.TumunuOkuAsync(_oturum);
            await YukleAsync();
        }));
        _govde.Controls.Add(arac, 0, 1);

        var alan = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        alan.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
        alan.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        _grid.Dock = DockStyle.Fill;
        _view = new GridView(_grid);
        _grid.MainView = _view;
        _view.OptionsBehavior.Editable = false;
        _view.OptionsView.ShowGroupPanel = false;
        _view.OptionsView.ColumnAutoWidth = false;
        _view.Columns.AddVisible("Durum", "Durum").Width = 80;
        _view.Columns.AddVisible("Baslik", "Bildirim").Width = 220;
        var tarih = _view.Columns.AddVisible("Tarih", "Tarih");
        tarih.Width = 160;
        tarih.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
        tarih.DisplayFormat.FormatString = "dd.MM.yyyy HH:mm";
        YurtTablo.Uyarla(_grid, _view,false);arac.Controls.Add(Alan7.Bul(_view,"Bildirim ara",245));
        _view.FocusedRowChanged += (_, _) => DetayGoster();
        alan.Controls.Add(_grid, 0, 0);

        var detay = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4,
            Tag = YurtTema.Kart, Padding = new Padding(16), Margin = new Padding(10, 3, 3, 3)
        };
        detay.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        detay.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
        detay.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        detay.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        detay.Controls.Add(YurtTema.Baslik("Bildirim detayı", 11, true), 0, 0);
        detay.Controls.Add(_konu, 0, 1);
        detay.Controls.Add(_tarih, 0, 2);
        _mesaj.Dock = DockStyle.Fill;
        _mesaj.Properties.ReadOnly = true;
        detay.Controls.Add(_mesaj, 0, 3);
        alan.Controls.Add(detay, 1, 0);
        _govde.Controls.Add(alan, 0, 2);
        Controls.Add(_govde);
        Shown += async (_, _) => await GuvenliAsync(YukleAsync);
    }

    internal override async void SayfaYenidenAcildi() => await GuvenliAsync(YukleAsync);

    private BildirimKaydi? Secili() =>
        _view.GetFocusedRow() is BildirimSatiri satir
            ? _bildirimler.FirstOrDefault(x => x.Id == satir.Id) : null;

    private void DetayGoster()
    {
        var b = Secili();
        _konu.Text = b?.Baslik ?? "Bildirim seçin";
        _tarih.Text = b == null ? "" : b.Tarih.ToLocalTime().ToString("dd.MM.yyyy HH:mm");
        _mesaj.Text = b?.Mesaj ?? "Listeden bir bildirim seçerek ayrıntısını okuyabilirsiniz.";
    }

    private void ListeyiGoster()
    {
        IEnumerable<BildirimKaydi> liste = _bildirimler;
        if (_filtre.SelectedIndex == 1) liste = liste.Where(b => !b.OkunduMu);
        if (_filtre.SelectedIndex == 2) liste = liste.Where(b => b.OkunduMu);
        var satirlar = liste.OrderBy(b => b.OkunduMu).ThenByDescending(b => b.Tarih)
            .Select(b => new BildirimSatiri(b.Id, b.OkunduMu ? "Okundu" : "Yeni", b.Baslik, b.Tarih.ToLocalTime())).ToList();
        _grid.DataSource = satirlar;
        DetayGoster();
        SayacDegisti?.Invoke(_bildirimler.Count(b => !b.OkunduMu));
        _sayac.Text = $"{_bildirimler.Count(b => !b.OkunduMu)} yeni · {_bildirimler.Count} toplam · {satirlar.Count} gösteriliyor";
    }

    private SimpleButton Buton(string metin, Func<Task> islem)
    {
        var b = new YdButon { Text = metin, Size = new Size(145, 40) };
        b.Click += async (_, _) => await GuvenliAsync(islem);
        return b;
    }

    private async Task GuvenliAsync(Func<Task> islem)
    {
        if (_yukleniyor) return;
        _yukleniyor = true;
        _govde.Enabled = false;
        try { await islem(); }
        catch { if (!IsDisposed) XtraMessageBox.Show("Bildirim işlemi gerçekleştirilemedi. Bağlantınızı kontrol edin."); }
        finally
        {
            _yukleniyor = false;
            if (!IsDisposed) _govde.Enabled = true;
        }
    }

    private async Task YukleAsync()
    {
        var veri = await BildirimApiClient.ListeleAsync(_oturum);
        if (IsDisposed) return;
        _bildirimler = veri.ToList();
        ListeyiGoster();
    }
}
