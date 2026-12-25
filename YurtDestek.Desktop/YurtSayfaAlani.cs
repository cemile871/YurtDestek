using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Drawing;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace YurtDestek.Desktop;

// Ana pencereye gömülü, tek örnekli sayfalar. Menü görünür kalır.
internal sealed class YurtSayfaAlani : Panel
{
    private readonly Form _sahip;
    private readonly Dictionary<string, Control> _sayfalar = new();
    private readonly Dictionary<string, SimpleButton> _butonlar = new();
    private Control? _aktif;

    internal YurtSayfaAlani(Form sahip)
    {
        _sahip = sahip;
        Dock = DockStyle.Fill;
        Margin = new Padding(0);
    }

    internal YurtFormu? AktifSayfa => _aktif as YurtFormu;

    internal void AnaSayfa(string ad, Control kontrol)
    {
        _sayfalar.Add(ad, kontrol);
        kontrol.Dock = DockStyle.Fill;
        Controls.Add(kontrol);
        _aktif = kontrol;
    }

    internal void MenuEkle(string ad, SimpleButton buton)
    {
        _butonlar.Add(ad, buton);
    }

    internal void Goster(string ad, Func<YurtFormu>? olustur = null)
    {
        if (IsDisposed || _sahip.IsDisposed) return;
        bool mevcut = _sayfalar.TryGetValue(ad, out var sayfa);
        if (!mevcut)
        {
            if (olustur == null) return;
            var form = olustur();
            form.TopLevel = false;
            form.FormBorderStyle = FormBorderStyle.None;
            form.MinimumSize = Size.Empty;
            form.MaximumSize = Size.Empty;
            form.WindowState = FormWindowState.Normal;
            form.Dock = DockStyle.Fill;
            sayfa = form;
            _sayfalar.Add(ad, sayfa);
            Controls.Add(sayfa);
        }
        if (sayfa == null) return;
        bool degisti = _aktif != sayfa;
        if (degisti)
        {
            _aktif?.Hide();
            _aktif = sayfa;
        }
        foreach (var item in _butonlar)
            item.Value.Tag = item.Key == ad ? YurtTema.AnaButon : YurtTema.YanButon;
        sayfa.Show();
        sayfa.BringToFront();
        YurtTema.Uygula(_sahip);
        if (mevcut && degisti && sayfa is YurtFormu formSayfa) formSayfa.SayfaYenidenAcildi();
    }
}

internal static class YurtTablo
{
    // Büyük ekranda bütün alanı kullan; küçük ekranda metni ezmek yerine kaydır.
    internal static void Uyarla(GridControl grid, GridView view, bool arama = true)
    {
        var sutunlar = view.Columns.Cast<DevExpress.XtraGrid.Columns.GridColumn>()
            .Where(c => c.Visible).ToArray();
        var genislikler = sutunlar.Select(c => c.Width).ToArray();
        for (int i = 0; i < sutunlar.Length; i++)
            sutunlar[i].MinWidth = Math.Max(48, genislikler[i] * 85 / 100);
        int enAz = sutunlar.Sum(c => c.MinWidth) + 28;
        void Boyutlandir()
        {
            bool sigar = grid.ClientSize.Width >= enAz;
            if (view.OptionsView.ColumnAutoWidth != sigar)
            {
                view.OptionsView.ColumnAutoWidth = sigar;
                if (!sigar)
                    for (int i = 0; i < sutunlar.Length; i++)
                        sutunlar[i].Width = genislikler[i];
            }
        }
        grid.SizeChanged += (_, _) => Boyutlandir();
        view.OptionsView.ColumnAutoWidth = true;
        view.OptionsFind.AlwaysVisible = arama;
        view.OptionsView.ShowAutoFilterRow = false;
        Boyutlandir();
    }
}
