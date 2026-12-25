using System.Drawing;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using YurtDestek.Core.Enums;

namespace YurtDestek.Desktop;

internal static class YurtModern
{
    internal static Label Metin(string metin, float boyut=11, bool kalin=false, bool soluk=false) =>
        new() { Text=metin, Dock=DockStyle.Fill, Font=new Font("Segoe UI",boyut,kalin?FontStyle.Bold:FontStyle.Regular),
            Tag=soluk?YurtTema.Soluk:null, AutoEllipsis=true, TextAlign=ContentAlignment.MiddleLeft };
    internal static SimpleButton Buton(string metin,Action e,bool ana=false,int genislik=145)
    {
        var b=new YdButon { Text=metin,Width=genislik,Height=42,Tag=ana?YurtTema.AnaButon:null };
        b.Click+=(_,_)=>e(); return b;
    }
    internal static TableLayoutPanel Kart(int satir,params int[] yukseklik)
    {
        var p=new TableLayoutPanel { Tag=YurtTema.Kart,ColumnCount=1,RowCount=satir,Dock=DockStyle.Fill,Padding=new Padding(16),Margin=new Padding(0,0,0,10) };
        for(int i=0;i<satir;i++) p.RowStyles.Add(i<yukseklik.Length?new RowStyle(SizeType.Absolute,yukseklik[i]):new RowStyle(SizeType.Percent,100));
        return p;
    }
    internal static FlowLayoutPanel Araclar() => new(){Dock=DockStyle.Fill,WrapContents=true,AutoScroll=true,Margin=new Padding(0)};
    internal static string Tarih(DateTime tarih)=>(tarih.Kind==DateTimeKind.Unspecified?DateTime.SpecifyKind(tarih,DateTimeKind.Utc):tarih).ToLocalTime().ToString("dd.MM.yyyy HH:mm");
    internal static string DurumTag(ArizaDurumu durum)=>durum switch {
        ArizaDurumu.Cozuldu or ArizaDurumu.Kapatildi=>YurtTema.YesilDeger,ArizaDurumu.TekrarAcildi=>YurtTema.KirmiziDeger,
        ArizaDurumu.Inceleniyor=>YurtTema.TuruncuDeger,ArizaDurumu.PersonelAtandi or ArizaDurumu.Islemde=>YurtTema.MaviDeger,_=>YurtTema.Soluk };
    internal static bool Acik(ArizaDurumu d)=>d is not (ArizaDurumu.Cozuldu or ArizaDurumu.Kapatildi or ArizaDurumu.IptalEdildi);
    internal static Control ArizaKart(ArizaApiKaydi a,Action detay,Action? islem=null,bool degerlendir=false)
    {
        var p=Kart(3,32,29,52);p.Padding=new Padding(16,8,12,8);p.AccessibleDescription="vurgu";
        var bas=Metin($"#{a.Id}  ·  {a.Baslik}",14,true);p.Controls.Add(bas,0,0);
        var bilgi=Metin($"{a.Kategori}   •   {a.Blok}-{a.OdaNumarasi}   •   {Tarih(a.OlusturmaTarihi)}",11,false,true);
        p.Controls.Add(bilgi,0,1);
        var alt=new TableLayoutPanel{Margin=Padding.Empty,Dock=DockStyle.Fill,ColumnCount=2,RowCount=1};
        alt.RowStyles.Add(new RowStyle(SizeType.Percent,100));alt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));alt.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,islem==null?126:degerlendir?300:245));
        bool gecikmis=Acik(a.Durum)&&DateTime.UtcNow-(a.OlusturmaTarihi.Kind==DateTimeKind.Unspecified?DateTime.SpecifyKind(a.OlusturmaTarihi,DateTimeKind.Utc):a.OlusturmaTarihi.ToUniversalTime())>TimeSpan.FromHours(48);
        var durum=Metin($"{YurtTema.DurumMetni(a.Durum)}  ·  {YurtTema.OncelikMetni(a.Oncelik)}"+(gecikmis?"  ·  48 saati aştı":""),11,true);
        durum.Tag=gecikmis?YurtTema.TuruncuDeger:DurumTag(a.Durum);alt.Controls.Add(durum,0,0);
        var arac=Araclar();arac.WrapContents=false;arac.AutoScroll=false;arac.Controls.Add(Buton("Detay",detay,false,112));if(islem!=null)arac.Controls.Add(Buton(degerlendir?"★  Değerlendir":"İşlemler",islem,true,degerlendir?163:112));
        alt.Controls.Add(arac,1,0);p.Controls.Add(alt,0,2);return p;
    }
    internal static Control BildirimKart(BildirimKaydi a,Action? oku,Action? detay)
    {
        var p=Kart(4,30,46,28,52);p.Padding=new Padding(16,10,12,10);if(!a.OkunduMu)p.AccessibleDescription="vurgu";
        var h=Metin((a.OkunduMu?"Okundu  ·  ":"Yeni  ·  ")+a.Baslik,13,true);h.Tag=a.OkunduMu?YurtTema.Soluk:YurtTema.MaviDeger;
        p.Controls.Add(h,0,0);p.Controls.Add(Metin(a.Mesaj,11),0,1);
        p.Controls.Add(Metin(Tarih(a.Tarih),10,false,true),0,2);
        var ar=Araclar();ar.AutoScroll=false;if(oku!=null)ar.Controls.Add(Buton("Okundu işaretle",oku,false,170));
        if(detay!=null)ar.Controls.Add(Buton("Arızayı görüntüle",detay,true,210));p.Controls.Add(ar,0,3);return p;
    }
}

// A bounded vertical card list; widths follow actual available client space.
internal sealed class YurtKartAkisi : FlowLayoutPanel
{
    internal YurtKartAkisi()
    {
        DoubleBuffered=true;Dock=DockStyle.Fill;FlowDirection=FlowDirection.TopDown;WrapContents=false;AutoScroll=true;Padding=new Padding(0,0,4,0);
        Resize+=(_,_)=>Boyutla();
    }
    internal void Boyutla(){int w=Math.Max(240,ClientSize.Width-SystemInformation.VerticalScrollBarWidth-12);
        foreach(Control c in Controls){c.Width=w;c.Dock=DockStyle.None;}}
    internal void Ekle(Control c,int h){c.Dock=DockStyle.None;
        if(c is TableLayoutPanel t && t.Tag as string==YurtTema.Kart && t.RowStyles.Count>0 && t.RowStyles.Cast<RowStyle>().All(x=>x.SizeType==SizeType.Absolute))
            h=Math.Max(h,t.Padding.Vertical+(int)t.RowStyles.Cast<RowStyle>().Sum(x=>x.Height)+6);
        c.Height=h;c.Margin=new Padding(0,0,0,10);c.Width=Math.Max(240,ClientSize.Width-SystemInformation.VerticalScrollBarWidth-12);Controls.Add(c);}
    internal void Temizle(){foreach(Control c in Controls.Cast<Control>().ToArray())c.Dispose();Controls.Clear();}
}

internal sealed class MorBaslik:Control
{
    readonly string _bas,_alt,_tip;
    public MorBaslik(string bas,string alt,string tip="robot"){
        _bas=bas;_alt=alt;_tip=tip;Dock=DockStyle.Fill;DoubleBuffered=true;ResizeRedraw=true;
        AccessibleName=bas+" "+alt;Margin=Padding.Empty;
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        if(Width<5||Height<5)return;
        var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using var grd=new System.Drawing.Drawing2D.LinearGradientBrush(ClientRectangle,Color.FromArgb(52,41,127),Color.FromArgb(111,80,212),12f);
        g.FillRectangle(grd,ClientRectangle);
        using var soluk=new SolidBrush(Color.FromArgb(28,255,255,255));
        for(int i=0;i<3;i++)g.FillEllipse(soluk,Width-258+i*85,-75+i*22,210,210);
        using var h=new Font("Segoe UI",Height<100?16:20,FontStyle.Bold);
        using var a=new Font("Segoe UI",10.5f);
        var flags=TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix;
        int w=Math.Max(20,Width-158);
        TextRenderer.DrawText(g,_bas,h,new Rectangle(22,Height/2-39,w,44),Color.White,flags);
        TextRenderer.DrawText(g,_alt,a,new Rectangle(24,Height/2+6,w,32),Color.FromArgb(228,228,255),flags);
        g.TranslateTransform(Width-71,Height/2);
        using var mint=new SolidBrush(Color.FromArgb(130,255,218));
        using var navy=new SolidBrush(Color.FromArgb(32,34,86));
        using var pen=new Pen(Color.White,4);
        if(_tip=="profil"){
            g.FillEllipse(Brushes.White,-38,-38,76,76);
            var ad=string.Concat(_bas.Split(' ',StringSplitOptions.RemoveEmptyEntries).Take(2).Select(z=>z[0])).ToUpper();
            using var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center};
            g.DrawString(ad,h,navy,new RectangleF(-38,-38,76,76),fmt);
        }else if(_tip=="tamir"){
            g.RotateTransform(40);g.FillEllipse(Brushes.White,-17,-34,34,33);
            g.FillRectangle(Brushes.White,-6,-8,12,40);g.FillEllipse(Brushes.White,-9,23,18,18);
            g.FillRectangle(navy,-7,-35,14,19);g.FillEllipse(navy,-4,27,8,8);
            g.FillEllipse(mint,21,-2,13,13);g.FillEllipse(mint,-35,10,8,8);
        }else{
            g.DrawLine(pen,0,-12,0,-31);g.FillEllipse(mint,-6,-38,12,12);
            g.FillEllipse(Brushes.White,-36,-23,72,54);g.FillEllipse(navy,-28,-15,56,36);
            g.FillEllipse(mint,-17,-4,8,13);g.FillEllipse(mint,9,-4,8,13);
            g.FillEllipse(mint,-44,-3,8,16);g.FillEllipse(mint,36,-3,8,16);
        }
    }
}
