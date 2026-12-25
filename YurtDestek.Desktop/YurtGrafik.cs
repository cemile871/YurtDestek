using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;

namespace YurtDestek.Desktop;

internal sealed class YurtGrafik : Control
{
    private readonly string _baslik;
    private readonly bool _cift;
    private (string Ad, int Toplam, int Cozulmus)[] _veri = Array.Empty<(string,int,int)>();
    private readonly Font _yazi = new("Segoe UI", 11);
    private readonly Font _baslikFont = new("Segoe UI", 15, FontStyle.Bold);
    internal YurtGrafik(string baslik, bool cift)
    {
        _baslik = baslik; _cift = cift; Dock = DockStyle.Fill;
        DoubleBuffered = true; ResizeRedraw = true; Margin = new Padding(6);
    }
    internal void Veri(IEnumerable<(string Ad, int Toplam, int Cozulmus)> veri)
    {
        _veri = veri.ToArray(); Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.Clear(YurtTema.Yuzey);
        using var cizgi = new Pen(YurtTema.Cizgi);
        if (Width < 10 || Height < 10) return;
        e.Graphics.DrawRectangle(cizgi, 0, 0, Width-1, Height-1);
        TextRenderer.DrawText(e.Graphics, _baslik, _baslikFont, new Rectangle(15, 12, Math.Max(1, Width-30), 32), YurtTema.Metin, TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        if (_veri.Length == 0)
        {
            TextRenderer.DrawText(e.Graphics, "Seçili dönemde veri yok.", _yazi, new Rectangle(16, 58, Math.Max(1,Width-32), 38), YurtTema.Ikincil, TextFormatFlags.Left); return;
        }
        int label = Math.Min(200, Math.Max(85, Width/3));
        int alan = Math.Max(1, Width - label - 64);
        int max = Math.Max(1, _veri.Max(x => x.Toplam));
        int satir = Math.Min(48,Math.Max(_cift ? 35 : 28, (Height-74)/_veri.Length));
        using var mavi = new SolidBrush(YurtTema.Mavi);
        using var yesil = new SolidBrush(YurtTema.Yesil);
        for (int i=0; i<_veri.Length; i++)
        {
            int y = 50 + satir*i; if (y+satir > Height-8) break;
            var x = _veri[i];
            TextRenderer.DrawText(e.Graphics, x.Ad, _yazi, new Rectangle(12,y,label-18,satir), YurtTema.Metin, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            int w = (int)(alan*(double)x.Toplam/max);
            e.Graphics.FillRectangle(mavi, label,_cift?y+3:y+(satir-16)/2,w,_cift?12:16);
            TextRenderer.DrawText(e.Graphics, x.Toplam.ToString(),_yazi,new Rectangle(label+w+3,_cift?y:y+(satir-24)/2,58,24),YurtTema.Metin,TextFormatFlags.Left);
            if (_cift)
            {
                int z=(int)(alan*(double)x.Cozulmus/max);
                e.Graphics.FillRectangle(yesil,label,y+19,z,10);
                TextRenderer.DrawText(e.Graphics, x.Cozulmus.ToString(),_yazi,new Rectangle(label+z+3,y+14,58,21),YurtTema.Metin,TextFormatFlags.Left);
            }
        }
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing) { _yazi.Dispose(); _baslikFont.Dispose(); }
        base.Dispose(disposing);
    }
}
