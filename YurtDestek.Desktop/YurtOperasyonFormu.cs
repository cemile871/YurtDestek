using System.Drawing;
using System.Windows.Forms;
using DevExpress.XtraEditors;

namespace YurtDestek.Desktop;

internal sealed class YurtOperasyonFormu : YurtFormu
{
    private readonly OturumBilgisi _oturum;private readonly Action<int> _filtre;private readonly YurtKartAkisi _akis=new();
    private readonly Label _durum=YurtModern.Metin("Yükleniyor…",11,false,true);
    private bool _yukleniyor;
    private OperasyonVerisi? _veri;
    private AnalizVeri? _analiz;
    private int _istekNo;
    private async Task AnalizYukle()
    {
        int sira=++_istekNo;
        if(_bolum.SelectedIndex is not (0 or 8))return;
        try{
            var a=await YurtVeriApi.Getir<AnalizVeri>(_oturum,"api/ariza/analiz");
            if(IsDisposed||sira!=_istekNo||_bolum.SelectedIndex is not (0 or 8))return;
            if(System.Text.Json.JsonSerializer.Serialize(a)==System.Text.Json.JsonSerializer.Serialize(_analiz))return;
            _analiz=a;var pos=_akis.AutoScrollPosition;Goster();_akis.AutoScrollPosition=new Point(0,-pos.Y);
        }catch{if(!IsDisposed)_durum.Text="Analiz verisi alınamadı.";}
    }
    private readonly System.Windows.Forms.ComboBox _bolum=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=260,AccessibleName="Genel bakış bölümü"};
    private readonly System.Windows.Forms.ComboBox _hizli=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=206,AccessibleName="Arıza filtresi"};
    internal YurtOperasyonFormu(OturumBilgisi oturum,Action<int> filtre)
    {
        _oturum=oturum;_filtre=filtre;
        var p=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,Padding=new Padding(22)};
        foreach(int h in new[]{54,34,56})p.RowStyles.Add(new RowStyle(SizeType.Absolute,h));
        p.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        p.Controls.Add(YurtModern.Metin("Genel bakış",23,true),0,0);
        p.Controls.Add(_durum,0,1);
        var ar=YurtModern.Araclar();
        _bolum.Items.AddRange(new[]{"Özet ve öncelikli işler","Son arızalar","Tekrar açılanlar","Son 7 gün","Son 30 gün","Bloklar","Kategoriler","Personel iş yükü","İstatistikler"});
        _bolum.SelectedIndex=0;
        _bolum.SelectedIndexChanged+=(_,_)=>{Goster();_ = AnalizYukle();};
        _hizli.Items.AddRange(new[]{"Tüm arızalar","Açık","İşlemde","Çözülen / kapalı","Acil","48 saati aşan","İptal edilen","Atama bekleyen","Bugün gelen","Bugün çözülen","Tekrar açılan"});
        _hizli.SelectedIndex=1;
        ar.Controls.Add(new Alan7(_bolum,282,"\uECA5")); ar.Controls.Add(new Alan7(_hizli,245,"\uE71C"));
        ar.Controls.Add(YurtModern.Buton("Listeyi aç",()=>_filtre(_hizli.SelectedIndex),true,145));
        p.Controls.Add(ar,0,2);p.Controls.Add(_akis,0,3);Controls.Add(p);
        Shown+=async(_,_)=>await Yukle();
    }
    internal override async void SayfaYenidenAcildi()=>await Yukle();
    internal override async void OtomatikGuncelle()=>await Yukle();
    private async Task Yukle()
    {
        if(IsDisposed||_yukleniyor)return;
        _yukleniyor=true;
        try {
            var v=await YurtVeriApi.Getir<OperasyonVerisi>(_oturum,"api/ariza/operasyon");
            if(IsDisposed)return;
            if(_bolum.SelectedIndex is 0 or 8)_ = AnalizYukle();
            if(Ayni(v,_veri!=null) && !_durum.Text.StartsWith("Güncellenemedi"))return;
            _veri=v;
            var pos=_akis.AutoScrollPosition;
            Goster();
            _akis.AutoScrollPosition=new Point(0,-pos.Y);
            _durum.Text=$"Bugün   ·   {v.BugunYeni} yeni   ·   {v.BugunCozulen} çözüldü   ·   {v.Islemde} işlemde     |     {DateTime.Now:HH:mm}";
        } catch {if(!IsDisposed)_durum.Text="Güncellenemedi. Bağlantınızı kontrol edin.";}
        finally {_yukleniyor=false;}
    }
    private void Goster()
    {
        var v=_veri; if(v==null || IsDisposed)return;
        _akis.SuspendLayout();
        try {
            _akis.Temizle();
            _akis.Ekle(DurumKarti.Dizi(
                ("Açık arıza",v.Acik,1,()=>_filtre(1)),("Acil",v.Acil,4,()=>_filtre(4)),
                ("Atama bekleyen",v.Atanmamis,0,()=>_filtre(7)),("48 saati aşan",v.Gecikmis,4,()=>_filtre(5)),
                ("Bugün çözülen",v.BugunCozulen,2,()=>_filtre(9))),102);
            int n=_bolum.SelectedIndex;
            if(n is 0 or 8){
                if(_analiz is {} a){
                    _akis.Ekle(YurtModern.Metin($"Toplam  {a.Toplam}      •      Çözülen  {a.Cozulen}      •      Ortalama çözüm  "+(a.Saat.HasValue?$"{a.Saat:0.0} saat":"—"),12,true),42);
                    var ay=new OzetGrafik("Son 6 ayda bildirilenler","ay");
                    ay.Veri(a.Aylar.Select(x=>(x.Ad,x.Sayi)));
                    var kategori=new OzetGrafik("Arıza kategorileri","halka");
                    kategori.Veri(a.Kategoriler.Select(x=>(x.Ad,x.Sayi)));
                    var kat=new OzetGrafik("Katlara göre arızalar","cubuk");
                    kat.Veri(a.Katlar.Select(x=>(x.Ad,x.Sayi)),a.Toplam);
                    Grup(ay,kategori,kat);
                    if(n==8){
                        var blok=new OzetGrafik("Bloklar · açık arızalar","cubuk");
                        blok.Veri(v.Bloklar.Take(8).Select(x=>(x.Ad,x.Sayi)),v.Acik);
                        var tur=new OzetGrafik("Açık arıza türleri","halka");
                        tur.Veri(v.Kategoriler.Select(x=>(x.Ad,x.Sayi)));
                        var ekip=new OzetGrafik("Personel iş yükü","cubuk");
                        ekip.Veri(v.Personeller.Take(8).Select(x=>(x.Ad,x.Sayi)),v.Personeller.Sum(x=>x.Sayi));
                        Grup(blok,tur,ekip);
                        var trend=new YurtTrendGrafik();trend.Veri(v.Gunler);_akis.Ekle(trend,310);
                    }
                }else _akis.Ekle(YurtModern.Metin("İstatistikler hazırlanıyor…"),56);
                if(n==0){
                    Liste("Acil veya 48 saati aşan",v.Kritik);
                    if(v.Kritik.Count==0)Liste("Son arızalar",v.Son);
                }
            }
            else if(n==1)Liste("Son bildirilen arızalar",v.Son);
            else if(n==2)Liste("Tekrar açılan arızalar",v.Tekrar);
            else if(n==3 || n==4){
                var chart=new YurtTrendGrafik();chart.Veri(n==3?v.Gunler.TakeLast(7).ToList():v.Gunler);
                _akis.Ekle(chart,330);
            }
            else {
                var grup=n==5?v.Bloklar:n==6?v.Kategoriler:v.Personeller;
                var grafik=new YurtGrafik(n==5?"Bloklara göre açık arızalar":n==6?"Kategorilere göre açık arızalar":"Personel iş yükü",false);
                grafik.Veri(grup.Select(x=>(x.Ad,x.Sayi,0)));_akis.Ekle(grafik,Math.Max(140,90+grup.Count*38));
            }
        } finally{_akis.ResumeLayout(true);}
        YurtTema.Uygula(this);
    }
    private void Grup(params Control[] grafikler){
        var p=new TableLayoutPanel{Margin=Padding.Empty};
        int son=0;
        void Boyut(){
            int adet=p.Width>=1000?3:1;if(adet==son)return;son=adet;
            p.SuspendLayout();
            p.ColumnStyles.Clear();p.RowStyles.Clear();
            p.ColumnCount=3;p.RowCount=3;
            for(int i=0;i<3;i++)p.SetCellPosition(grafikler[i],new TableLayoutPanelCellPosition(i%adet,i/adet));
            p.ColumnCount=adet;p.RowCount=3/adet;
            for(int i=0;i<adet;i++)p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100f/adet));
            for(int i=0;i<3/adet;i++)p.RowStyles.Add(new RowStyle(SizeType.Absolute,298));
            p.Height=298*(3/adet);p.ResumeLayout(true);
        }
        p.ColumnCount=3;p.RowCount=1;
        for(int i=0;i<3;i++)p.Controls.Add(grafikler[i],i,0);
        _akis.Ekle(p,298);p.SizeChanged+=(_,_)=>Boyut();Boyut();
    }
    private void Liste(string baslik,List<ArizaApiKaydi> liste)
    {
        _akis.Ekle(YurtModern.Metin(baslik,17,true),42);
        if(liste.Count==0)_akis.Ekle(YurtModern.Metin("Kayıt bulunmuyor.",11,false,true),44);
        foreach(var a in liste)_akis.Ekle(YurtModern.ArizaKart(a,()=>{using var f=new ArizaDetayFormu(_oturum,a.Id);f.ShowDialog(this);},()=>_ = Yon(a.Id)),144);
    }
    private async Task Yon(int id){try{var a=await ArizaDetayApiClient.ArizaGetirAsync(_oturum,id);if(IsDisposed)return;using var f=new YoneticiArizaIslemFormu(_oturum,a);if(f.ShowDialog(this)==DialogResult.OK)await Yukle();}catch{if(!IsDisposed)_durum.Text="İşlem açılamadı.";}}
}

internal sealed class YurtTrendGrafik:Control
{
    private List<GunVerisi> _veri=new();private readonly Font _font=new("Segoe UI",11);
    internal YurtTrendGrafik(){Dock=DockStyle.Fill;DoubleBuffered=true;ResizeRedraw=true;}
    internal void Veri(List<GunVerisi> v){_veri=v;Invalidate();}
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);e.Graphics.Clear(YurtTema.Yuzey);
        if(Width<140||Height<100)return;
        TextRenderer.DrawText(e.Graphics,"Yeni arızalar  /  Çözülen arızalar",_font,new Point(9,5),YurtTema.Metin);
        if(_veri.Count==0){TextRenderer.DrawText(e.Graphics,"Veri bulunmuyor.",_font,new Point(9,50),YurtTema.Ikincil);return;}
        int l=35,t=68,w=Width-65,h=Height-110;
        int max=Math.Max(1,_veri.Max(x=>Math.Max(x.Yeni,x.Cozulen)));
        using var c=new Pen(YurtTema.Cizgi);using var m=new SolidBrush(YurtTema.Mavi);using var y=new SolidBrush(YurtTema.Yesil);
        e.Graphics.DrawLine(c,l,t+h,l+w,t+h);e.Graphics.DrawLine(c,l,t,l,t+h);
        TextRenderer.DrawText(e.Graphics,max.ToString(),_font,new Point(4,t),YurtTema.Metin);
        TextRenderer.DrawText(e.Graphics,"0",_font,new Point(6,t+h-15),YurtTema.Metin);
        float step=w/(float)_veri.Count;float bw=Math.Max(1,step*.32f);
        for(int i=0;i<_veri.Count;i++){var v=_veri[i];float x=l+i*step;float a=h*v.Yeni/(float)max,b=h*v.Cozulen/(float)max;
            e.Graphics.FillRectangle(m,x+step*.11f,t+h-a,bw,a);e.Graphics.FillRectangle(y,x+step*.50f,t+h-b,bw,b);
            if(i==0||i==_veri.Count-1||(_veri.Count<=7&&step>45)||(i%7==0&&i<_veri.Count-3&&_veri.Count>7))
                TextRenderer.DrawText(e.Graphics,v.Gun,_font,new Rectangle(Math.Min(Width-62,(int)x),t+h+4,60,28),YurtTema.Metin,TextFormatFlags.Left);
        }
        e.Graphics.FillRectangle(m,10,39,12,12);TextRenderer.DrawText(e.Graphics,"Yeni",_font,new Point(25,35),YurtTema.Metin);
        e.Graphics.FillRectangle(y,100,39,12,12);TextRenderer.DrawText(e.Graphics,"Çözülen",_font,new Point(115,35),YurtTema.Metin);
    }
    protected override void Dispose(bool disposing){if(disposing)_font.Dispose();base.Dispose(disposing);}
}

internal record AnalizVeri(int Toplam,int Cozulen,double? Saat,List<OzetGrubu> Aylar,List<OzetGrubu> Kategoriler,List<OzetGrubu> Katlar);

internal sealed class OzetGrafik:Control
{
    readonly string _ad,_tip;
    (string Ad,int Sayi)[] _veri=Array.Empty<(string,int)>();
    int _toplam;
    internal OzetGrafik(string ad,string tip){
        _ad=ad;_tip=tip;Dock=DockStyle.Fill;Margin=new Padding(6);DoubleBuffered=true;ResizeRedraw=true;
        YdCiz.Yuvarla(this,17);
    }
    internal void Veri(IEnumerable<(string Ad,int Sayi)> kaynak,int toplam=0){
        _veri=kaynak.ToArray();_toplam=Math.Max(toplam,_veri.Sum(x=>x.Sayi));
        AccessibleName=_ad+"  "+string.Join(", ",_veri.Select(x=>x.Ad+" "+x.Sayi));Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e){
        int w=Width,h=Height;var g=e.Graphics;g.Clear(YurtTema.Yuzey);
        if(w<100||h<100)return;
        g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        YdCiz.Yazi(g,_ad,new Rectangle(16,11,w-32,34),w<380?11:13,YurtTema.Metin,true);
        if(_veri.Length==0||_toplam==0){
            YdCiz.Yazi(g,"Bu dönemde kayıt yok.",new Rectangle(8,54,w-16,h-64),10,YurtTema.Ikincil,false,true);return;
        }
        Color mor=YurtTema.Koyu?Color.FromArgb(172,148,255):Color.FromArgb(108,71,224);
        var renk=new[]{mor,Color.FromArgb(74,147,241),Color.FromArgb(31,183,154),Color.FromArgb(255,173,69),Color.FromArgb(242,102,138),Color.FromArgb(167,121,211),Color.FromArgb(113,134,177)};
        int max=Math.Max(1,_veri.Max(x=>x.Sayi));
        if(_tip=="ay"){
            int alt=h-43;using var ince=new Pen(YurtTema.Cizgi);using var cizgi=new Pen(mor,3);
            for(int i=0;i<5;i++){int y=alt-(alt-77)*i/4;g.DrawLine(ince,23,y,w-23,y);}
            var pts=_veri.Select((x,i)=>new Point(_veri.Length==1?w/2:34+i*(w-68)/(_veri.Length-1),alt-(int)(x.Sayi*(double)(alt-79)/max))).ToArray();
            if(pts.Length>1){
                using var alan=new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(0,50,w,h-50),Color.FromArgb(88,mor),Color.FromArgb(2,mor),90f);
                g.FillPolygon(alan,pts.Concat(new[]{new Point(pts.Last().X,alt),new Point(pts[0].X,alt)}).ToArray());g.DrawLines(cizgi,pts);
            }
            using var nokta=new SolidBrush(mor);
            for(int i=0;i<pts.Length;i++){
                var p=pts[i];g.FillEllipse(nokta,p.X-5,p.Y-5,10,10);
                YdCiz.Yazi(g,_veri[i].Sayi.ToString(),new Rectangle(p.X-26,p.Y-29,52,23),9,YurtTema.Metin,true,true);
                var ad=_veri[i].Ad;
                if(ad.Length>=2 && int.TryParse(ad[..2],out int ay)&&ay is >=1 and <=12)
                    ad=new[]{"Oca","Şub","Mar","Nis","May","Haz","Tem","Ağu","Eyl","Eki","Kas","Ara"}[ay-1];
                YdCiz.Yazi(g,ad,new Rectangle(p.X-25,alt+10,50,24),9,YurtTema.Ikincil,false,true);
            }
            return;
        }
        if(_tip=="halka"){
            var parca=_veri.Where(x=>x.Sayi>0).OrderByDescending(x=>x.Sayi).ToList();
            if(parca.Count>6){int kalan=parca.Skip(5).Sum(x=>x.Sayi);parca=parca.Take(5).ToList();parca.Add(("Kalan",kalan));}
            int d=Math.Min(Math.Min(w*36/100,h-88),210),y0=(h+42-d)/2;
            int satir=Math.Min(34,(h-62)/Math.Max(1,parca.Count));float aci=-90;
            for(int i=0;i<parca.Count;i++){
                var x=parca[i];float pay=360f*x.Sayi/_toplam;
                using var b=new SolidBrush(renk[i]);g.FillPie(b,14,y0,d,d,aci,pay);aci+=pay;
                int y=(h+45-parca.Count*satir)/2+i*satir;
                g.FillEllipse(b,d+27,y+satir/2-5,10,10);
                YdCiz.Yazi(g,x.Ad,new Rectangle(d+41,y,w-d-93,satir),9,YurtTema.Metin);
                YdCiz.Yazi(g,x.Sayi.ToString(),new Rectangle(w-48,y,46,satir),9,YurtTema.Metin,true,true);
            }
            using var ic=new SolidBrush(YurtTema.Yuzey);g.FillEllipse(ic,14+d/5,y0+d/5,d*3/5,d*3/5);
            YdCiz.Yazi(g,_toplam.ToString(),new Rectangle(14,y0,d,d),13,YurtTema.Metin,true,true);return;
        }
        int adEn=Math.Min(154,w/3),en=w-adEn-90;
        int yuk=Math.Min(52,(h-60)/Math.Max(1,_veri.Length));
        for(int i=0;i<_veri.Length;i++){
            var x=_veri[i];int y=48+i*yuk;
            YdCiz.Yazi(g,x.Ad,new Rectangle(14,y,adEn-18,yuk),10,YurtTema.Metin,true);
            YdCiz.Kutu(g,new Rectangle(adEn,y+yuk/2-6,en,12),6,YdCiz.Ton);
            if(x.Sayi>0)YdCiz.Kutu(g,new Rectangle(adEn,y+yuk/2-6,Math.Max(4,(int)(en*(double)x.Sayi/max)),12),6,mor);
            YdCiz.Yazi(g,$"{x.Sayi}  %{100.0*x.Sayi/_toplam:0}",new Rectangle(w-88,y,85,yuk),9,YurtTema.Ikincil,true,true);
        }
    }
}
