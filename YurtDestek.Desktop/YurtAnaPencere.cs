using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Drawing;
using System.Windows.Forms;
using DevExpress.XtraEditors;

namespace YurtDestek.Desktop;

public class YurtAnaPencere : YurtFormu
{
    private readonly OturumBilgisi _oturum;
    private readonly YurtSayfaAlani _sayfalar;
    private readonly TableLayoutPanel _ana = new() { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
    private readonly FlowLayoutPanel _menu = new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(12), Tag = YurtTema.Navigasyon };
    private readonly List<(SimpleButton Buton, string Metin, string Simge)> _menuButonlari = new();
    private readonly SimpleButton _bildirim;
    private readonly Label _marka, _rol;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 45000 };
    private bool _dar, _bildirimYukleniyor;
    private int? _okunmamis;

    protected YurtAnaPencere(OturumBilgisi oturum, bool yonetici)
    {
        _oturum = oturum;
        Text = "YurtDestek | " + (yonetici ? "Yönetici" : "Öğrenci");
        WindowState = FormWindowState.Maximized; ClientSize = new Size(1200, 760);
        MinimumSize = new Size(900, 540); StartPosition = FormStartPosition.CenterScreen;
        _sayfalar = new YurtSayfaAlani(this);
        _ana.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 255)); _ana.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var sol = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, Tag = YurtTema.Navigasyon, Margin = new Padding(0) };
        sol.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); sol.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
        sol.Controls.Add(_menu, 0, 0);
        var cikis = new SimpleButton { Text = "Çıkış yap", Dock = DockStyle.Fill, Tag = YurtTema.YanButon, Margin = new Padding(12, 6, 12, 12) };
        cikis.Click += (_, _) => DialogResult = DialogResult.OK;
        sol.Controls.Add(cikis, 0, 1);
        _ana.Controls.Add(sol, 0, 0); _ana.Controls.Add(_sayfalar, 1, 0); Controls.Add(_ana);
        _marka = new Label { Text = "YurtDestek", Size = new Size(206, 42), Font = new Font("Segoe UI", 20, FontStyle.Bold) };
        _rol = new Label { Text = yonetici ? "Yönetici" : "Öğrenci", Size = new Size(206, 32), Font = new Font("Segoe UI", 12), Tag = YurtTema.Soluk };
        _menu.Controls.Add(_marka); _menu.Controls.Add(_rol);
        var daralt = new SimpleButton { Text = "☰  Menüyü daralt", Size = new Size(212, 38), Tag = YurtTema.YanButon };
        _menu.Controls.Add(daralt);
        daralt.Click += (_, _) =>
        {
            _dar = !_dar;
            _ana.ColumnStyles[0].Width = _dar ? 92 : 255;
            _marka.Text = _dar ? "YD" : "YurtDestek"; _marka.Width = _dar ? 58 : 206;
            _rol.Visible = !_dar;
            daralt.Text = _dar ? "☰" : "☰  Menüyü daralt"; daralt.Width = _dar ? 58 : 212;
            foreach (var x in _menuButonlari)
            {
                x.Buton.Width = _dar ? 58 : 212; x.Buton.Text = _dar ? x.Simge : x.Simge + "  " + x.Metin;
            }
            BildirimYaz();
            cikis.Text = _dar ? "↪" : "Çıkış yap";
        };
        if (yonetici)
        {
            Ekle("Genel bakış", "▦", () => new YurtArizaListesi(oturum, true, true));
            Ekle("Arıza yönetimi", "⚒", () => new YurtArizaListesi(oturum, true));
            Ekle("Öğrenciler", "♙", () => new OgrenciYonetimFormu(oturum, false));
            Ekle("Teknik personel", "⚙", () => new PersonelYonetimFormu(oturum));
            Ekle("Raporlar", "▥", () => new RaporFormu(oturum));
        }
        else
        {
            Ekle("Arıza bildir", "+", () =>
            {
                var f = new ArizaBildirimFormu(oturum);
                f.SayfaTamamlandi += (_, _) => _sayfalar.Goster("Arızalarım", () => new YurtArizaListesi(oturum, false));
                return f;
            });
            Ekle("Arızalarım", "≡", () => new YurtArizaListesi(oturum, false));
            Ekle("Profilim", "♙", () => new YurtProfilFormu(oturum));
        }
        _bildirim = Ekle("Bildirimler", "●", () =>
        {
            var f = new BildirimFormu(oturum);
            f.SayacDegisti += adet => { _okunmamis = adet; BildirimYaz(); };
            return f;
        });
        Ekle("Ayarlar", "⚙", () => new YurtAyarlarFormu(oturum, yonetici));
        Shown += async (_, _) =>
        {
            if (yonetici) _sayfalar.Goster("Genel bakış", () => new YurtArizaListesi(oturum, true, true));
            else _sayfalar.Goster("Arızalarım", () => new YurtArizaListesi(oturum, false));
            await BildirimSayisi(); if (!IsDisposed) _timer.Start();
        };
        _timer.Tick += async (_, _) => { if (Visible && YurtTema.OtomatikYenile) await BildirimSayisi(); };
        Disposed += (_, _) => _timer.Dispose();
    }

    private SimpleButton Ekle(string ad, string simge, Func<YurtFormu> fabrika)
    {
        var b = new SimpleButton { Text = simge + "  " + ad, Size = new Size(212, 44), Tag = YurtTema.YanButon, Margin = new Padding(3, 3, 3, 3), ToolTip = ad };
        b.Click += (_, _) => _sayfalar.Goster(ad, fabrika);
        _menu.Controls.Add(b); _menuButonlari.Add((b, ad, simge)); _sayfalar.MenuEkle(ad, b);
        return b;
    }

    private void BildirimYaz()
    {
        if (IsDisposed) return;
        string adet = _okunmamis is > 0 ? " (" + _okunmamis + ")" : "";
        _bildirim.Text = _dar ? "●" + adet : "●  Bildirimler" + adet;
        _bildirim.ToolTip = "Bildirimler" + adet;
    }
    private async Task BildirimSayisi()
    {
        if (_bildirimYukleniyor || IsDisposed) return;
        _bildirimYukleniyor = true;
        try
        {
            var veri = await BildirimApiClient.ListeleAsync(_oturum);
            if (IsDisposed) return;
            _okunmamis = veri.Count(x => !x.OkunduMu); BildirimYaz();
        }
        catch { /* Bağlantı kesilirse son doğrulanmış sayı korunur. */ }
        finally { _bildirimYukleniyor = false; }
    }
}
