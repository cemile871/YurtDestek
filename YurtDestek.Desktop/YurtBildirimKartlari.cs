using System.Drawing;
using System.Windows.Forms;
using DevExpress.XtraEditors;

namespace YurtDestek.Desktop;

internal sealed class YurtBildirimKartlari:YurtFormu
{
    internal event Action<int>? SayacDegisti;
    private readonly OturumBilgisi _oturum;private readonly YurtKartAkisi _akis=new();private readonly Label _bilgi=YurtModern.Metin("",11,false,true);
    private readonly System.Windows.Forms.CheckBox _okunmamis=new(){Text="Yalnızca okunmamış",AutoSize=true,Padding=new Padding(5,10,5,0)};
    private readonly SimpleButton _onceki,_sonraki;private int _sayfa;private bool _mesgul;
    internal YurtBildirimKartlari(OturumBilgisi oturum)
    {
        _oturum=oturum;var p=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,Padding=new Padding(24)};
        p.RowStyles.Add(new RowStyle(SizeType.Absolute,52));p.RowStyles.Add(new RowStyle(SizeType.Absolute,60));p.RowStyles.Add(new RowStyle(SizeType.Percent,100));p.RowStyles.Add(new RowStyle(SizeType.Absolute,52));
        p.Controls.Add(YurtModern.Metin("Bildirimler",25,true),0,0);
        var ar=YurtModern.Araclar();ar.Controls.Add(new Alan7(_okunmamis,235,""));
        ar.Controls.Add(YurtModern.Buton("Tümünü okundu işaretle",()=>_ = TumunuOku(),false,250));p.Controls.Add(ar,0,1);p.Controls.Add(_akis,0,2);
        var alt=YurtModern.Araclar();_bilgi.Dock=DockStyle.None;_bilgi.Width=300;_bilgi.Height=42;alt.Controls.Add(_bilgi);
        _onceki=YurtModern.Buton("‹ Önceki",()=>{_sayfa=Math.Max(0,_sayfa-1);_ = Yukle();},false,100);_sonraki=YurtModern.Buton("Sonraki ›",()=>{_sayfa++;_ = Yukle();},false,100);
        alt.Controls.Add(_onceki);alt.Controls.Add(_sonraki);p.Controls.Add(alt,0,3);Controls.Add(p);
        _okunmamis.Checked=Tercih.Okunmamis;_okunmamis.CheckedChanged+=(_,_)=>{_sayfa=0;_ = Yukle();};Shown+=async(_,_)=>await Yukle();
    }
    internal override async void OtomatikGuncelle()
    {
        var pos=_akis.AutoScrollPosition;
        await Yukle(sessiz:true);
        if(!IsDisposed)_akis.AutoScrollPosition=new Point(0,-pos.Y);
    }
    internal override async void SayfaYenidenAcildi()=>await Yukle();
    private async Task Yukle(bool sessiz=false)
    {
        if(IsDisposed||_mesgul)return;_mesgul=true;bool ok=_okunmamis.Checked;int sayfa=_sayfa;if(!sessiz)_onceki.Enabled=_sonraki.Enabled=false;
        try{
            var v=await YurtVeriApi.Getir<BildirimSayfasi>(_oturum,$"api/bildirim/sayfa?sayfa={_sayfa}&okunmamis={_okunmamis.Checked.ToString().ToLowerInvariant()}");
            if(IsDisposed || ok!=_okunmamis.Checked || sayfa!=_sayfa || Ayni(new{v,_sayfa,_okunmamis.Checked},sessiz && !_bilgi.Text.Contains("alınamadı")))return;_sayfa=Math.Clamp(_sayfa,0,Math.Max(0,(v.Toplam-1)/25));_akis.SuspendLayout();
            try{_akis.Temizle();string? grup=null;
                foreach(var x in v.Kayitlar)
                {
                    var gun=x.Tarih.ToLocalTime().Date;string g=gun==DateTime.Today?"Bugün":gun==DateTime.Today.AddDays(-1)?"Dün":"Daha eski";
                    if(g!=grup){_akis.Ekle(YurtModern.Metin(g,15,true),35);grup=g;}
                    _akis.Ekle(YurtModern.BildirimKart(x,x.OkunduMu?null:()=>_ = Oku(x.Id),x.ArizaId is int id?()=>Detay(id):null),181);
                }
                if(v.Kayitlar.Count==0)_akis.Ekle(YurtModern.Metin("Gösterilecek bildirim yok.",14,true),55);
            }finally{_akis.ResumeLayout();}
            SayacDegisti?.Invoke(v.Okunmamis);_bilgi.Text=$"{v.Okunmamis} yeni · {v.Toplam} kayıt · Sayfa {_sayfa+1}";
            _onceki.Enabled=_sayfa>0;_sonraki.Enabled=(_sayfa+1)*25<v.Toplam;YurtTema.Uygula(this);
        }catch{if(!IsDisposed)_bilgi.Text="Bildirimler alınamadı.";}
        finally{_mesgul=false;if(!IsDisposed && ok!=_okunmamis.Checked)_ = Yukle();}
    }
    private async Task Oku(int id){if(_mesgul)return;_mesgul=true;try{await BildirimApiClient.OkunduAsync(_oturum,id);}catch{if(!IsDisposed)_bilgi.Text="Bildirim güncellenemedi.";return;}finally{_mesgul=false;}await Yukle();}
    private async Task TumunuOku(){if(_mesgul)return;_mesgul=true;try{await BildirimApiClient.TumunuOkuAsync(_oturum);_sayfa=0;}catch{if(!IsDisposed)_bilgi.Text="Bildirimler güncellenemedi.";return;}finally{_mesgul=false;}await Yukle();}
    private void Detay(int id){using var f=new ArizaDetayFormu(_oturum,id);f.ShowDialog(this);}
}
