using System.Drawing;
using System.Windows.Forms;
using DevExpress.XtraEditors;

namespace YurtDestek.Desktop;

internal sealed class YurtOgrenciAnaSayfa : YurtFormu
{
    private readonly OturumBilgisi _oturum;
    private readonly Action<int> _filtre;
    private readonly Action _yeni,_arizalar,_bildirimler;
    private readonly YurtKartAkisi _akis=new();
    private readonly Label _durum=YurtModern.Metin("Yükleniyor…",11,false,true);
    private bool _yukleniyor;
    internal YurtOgrenciAnaSayfa(OturumBilgisi oturum,Action yeni,Action arizalar,Action bildirimler,Action<int> filtre)
    {
        _filtre=filtre;_oturum=oturum;_yeni=yeni;_arizalar=arizalar;_bildirimler=bildirimler;
        var root=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=3,Padding=new Padding(24)};
        root.RowStyles.Add(new RowStyle(SizeType.Absolute,52));root.RowStyles.Add(new RowStyle(SizeType.Absolute,36));root.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        root.Controls.Add(YurtModern.Metin("Ana sayfa",25,true),0,0);
        var yenile=YurtModern.Araclar();
        _durum.Dock=DockStyle.None;_durum.Width=370;_durum.Height=28;yenile.Controls.Add(_durum);root.Controls.Add(yenile,0,1);
        root.Controls.Add(_akis,0,2);Controls.Add(root);Shown+=async(_,_)=>await Yukle();
    }
    internal override async void OtomatikGuncelle()
    {
        var pos=_akis.AutoScrollPosition;
        await Yukle();
        if(!IsDisposed)_akis.AutoScrollPosition=new Point(0,-pos.Y);
    }
    internal override async void SayfaYenidenAcildi()=>await Yukle();
    private async Task Yukle()
    {
        if(_yukleniyor||IsDisposed)return;_yukleniyor=true;
        try{
            var profil=YurtVeriApi.Getir<ProfilVerisi>(_oturum,"api/hesap/ben");
            var kayit=ArizaApiClient.SayfaAsync(_oturum,0,0,0,2,"","","","",CancellationToken.None,25);
            var bildirim=YurtVeriApi.Getir<BildirimSayfasi>(_oturum,"api/bildirim/sayfa");
            await Task.WhenAll(profil,kayit,bildirim);if(IsDisposed)return;
            var p=await profil;var a=await kayit;var b=await bildirim;
            if(Ayni(new{p,a,b},_akis.Controls.Count>0)){_durum.Text="Son kontrol · "+DateTime.Now.ToString("HH:mm");return;}
            _akis.SuspendLayout();try{
            _akis.Temizle();
            _akis.Ekle(new MorBaslik("Merhaba, "+_oturum.AdSoyad,$"Blok {p.Blok}    •    Oda {p.OdaNumarasi}    •    Yatak {p.YatakNumarasi?.ToString()??"Atanmamış"}"),122);
            var arac=YurtModern.Araclar();arac.WrapContents=false;
            arac.Controls.Add(YurtModern.Buton("Yeni arıza bildir",_yeni,true,220));
            arac.Controls.Add(YurtModern.Buton("Tüm arızalar",_arizalar,false,180));
            arac.Controls.Add(YurtModern.Buton("Tüm bildirimler",_bildirimler,false,190));_akis.Ekle(arac,54);
            var ozet=DurumKarti.Dizi(
                ("Toplam arıza",a.Toplam,0,()=>_filtre(0)),
                ("Açık arıza",a.Acik,1,()=>_filtre(1)),
                ("Çözülmüş / kapalı",a.Cozulmus,2,()=>_filtre(2)),
                ("48 saati aşan",a.Gecikmis,4,()=>_filtre(3)),
                ("Yeni bildirim",b.Okunmamis,3,_bildirimler));
            _akis.Ekle(ozet,102);
            _akis.Ekle(YurtModern.Metin("Son arızalar",16,true),42);
            foreach(var x in a.Kayitlar.Take(3))_akis.Ekle(YurtModern.ArizaKart(x,()=>{using var f=new ArizaDetayFormu(_oturum,x.Id);f.ShowDialog(this);}),144);
            if(a.Kayitlar.Count==0)_akis.Ekle(YurtModern.Metin("Henüz arıza bildiriminiz yok.",12,false,true),50);
            _akis.Ekle(YurtModern.Metin("Son bildirimler",16,true),42);
            foreach(var x in b.Kayitlar.Take(2))_akis.Ekle(YurtModern.BildirimKart(x,null,x.ArizaId is int id?()=>{using var f=new ArizaDetayFormu(_oturum,id);f.ShowDialog(this);}:null),181);
            if(b.Kayitlar.Count==0)_akis.Ekle(YurtModern.Metin("Henüz bildiriminiz yok.",12,false,true),48);
            }finally{_akis.ResumeLayout();} YurtTema.Uygula(this);_durum.Text="Son güncelleme: "+DateTime.Now.ToString("HH:mm");
        }catch{if(!IsDisposed)_durum.Text="Bilgiler alınamadı. Bağlantınızı kontrol edin.";}
        finally{_yukleniyor=false;}
    }
    private void Baslik(string metin,Action git,string buton)
    {
        var p=new TableLayoutPanel{ColumnCount=2,RowCount=1};p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));p.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,170));
        p.Controls.Add(YurtModern.Metin(metin,17,true),0,0);var b=YurtModern.Buton(buton,git);b.Dock=DockStyle.Fill;p.Controls.Add(b,1,0);_akis.Ekle(p,46);
    }
}
