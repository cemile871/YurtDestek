using YurtDestek.Core.Enums;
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
        var cikis = new YdButon { Text = "Çıkış yap", Dock = DockStyle.Fill, Tag = YurtTema.YanButon, Margin = new Padding(12, 6, 12, 12) };
        cikis.Click += (_, _) => DialogResult = DialogResult.OK;
        sol.Controls.Add(cikis, 0, 1);
        _ana.Controls.Add(sol, 0, 0); _ana.Controls.Add(_sayfalar, 1, 0); Controls.Add(_ana);
        _marka = new Label { Text = "YurtDestek", Size = new Size(206, 42), Font = new Font("Segoe UI", 20, FontStyle.Bold) };
        _rol = new Label { Text = (yonetici ? "Yönetici" : "Öğrenci") + " • " + oturum.AdSoyad, AutoEllipsis=true, Size = new Size(206, 45), Font = new Font("Segoe UI", 12), Tag = YurtTema.Soluk };
        var ust=new Panel{Size=new Size(214,52),Margin=Padding.Empty};
        _marka.SetBounds(3,0,169,48);
        _marka.Font=new Font("Segoe UI",17,FontStyle.Bold);
        var daralt=new YdButon {Size=new Size(40,38),Location=new Point(170,5),Tag=YurtTema.YanButon,
            ToolTip="Menüyü daralt veya genişlet",AccessibleName="Menü genişliği"};
        Tercih.Simge(daralt,"\uE700",Color.White);
        ust.Controls.Add(_marka);ust.Controls.Add(daralt);
        _menu.Controls.Add(ust);_menu.Controls.Add(_rol);
        _rol.Font=new Font("Segoe UI",10);_rol.Height=46;
        Tercih.Simge(cikis,"\uE8BB",Color.White);
        void Daralt()
        {
            _dar = !_dar;
            _ana.ColumnStyles[0].Width = _dar ? 96 : 255;
            _marka.Visible = _rol.Visible = !_dar;
            ust.Width=_dar?64:214;
            daralt.Left=_dar?11:170;
            foreach (var x in _menuButonlari)
            {
                x.Buton.Width = _dar ? 58 : 212; x.Buton.Text = _dar ? "" : x.Metin;
            }
            BildirimYaz();
            cikis.Text = _dar ? "" : "Çıkış yap";
            cikis.ToolTip="Çıkış yap";
            YurtTema.Uygula(this);
        }
        daralt.Click+=(_,_)=>Daralt();
        if (yonetici)
        {
            Ekle("Genel bakış", "▦", () => new YurtOperasyonFormu(oturum, ArizaFiltre));
            Ekle("Arıza yönetimi", "⚒", () => new YurtArizaListesi(oturum, true));
            Ekle("Bloklar ve odalar", "▥", () => new OdaYonetimFormu(oturum));
            Ekle("Öğrenciler", "♙", () => new OgrenciYonetimFormu(oturum, true));
            Ekle("Teknik personel", "⚙", () => new PersonelYonetimFormu(oturum));
            Ekle("Raporlar", "▥", () => new RaporFormu(oturum));
        }
        else
        {
            Ekle("Ana sayfa", "⌂", () => new YurtOgrenciAnaSayfa(oturum,YeniAriza,Arizalar,Bildirimler,OgrenciFiltre));
            Ekle("Arıza bildir", "+", () =>
            {
                var f = new ArizaBildirimFormu(oturum);
                f.SayfaTamamlandi += (_, _) => Arizalar();
                return f;
            });
            Ekle("Arızalarım", "≡", () => new YurtOgrenciArizaKartlari(oturum));
            Ekle("Profilim", "♙", () => new YurtProfilFormu(oturum));
        }
        Ekle("Yapay zekâ asistanı","✦",()=>new DestekSohbet(oturum));
        _bildirim = Ekle("Bildirimler", "●", () =>
        {
            var f = new YurtBildirimKartlari(oturum);
            f.SayacDegisti += adet => { _okunmamis = adet; BildirimYaz(); };
            return f;
        });
        Ekle("Ayarlar", "⚙", () => new YurtAyarlarFormu(oturum, yonetici));
        Ekle("Yardım", "?", () => new YurtYardimFormu(yonetici));
        var robot=new PictureBox{Size=new Size(185,218),Margin=new Padding(16,12,0,0),Image=YdCiz.Resim("robot"),
            SizeMode=PictureBoxSizeMode.Zoom,Cursor=Cursors.Hand,AccessibleName="Asistanı aç",Tag="robot"};
        robot.Click+=(_,_)=>_sayfalar.Goster("Yapay zekâ asistanı",()=>new DestekSohbet(oturum));
        _menu.Controls.Add(robot);
        void RobotBoyut(){
            var h=_menu.ClientSize.Height-136-_menuButonlari.Count*52;
            robot.Visible=!_dar && h>108;robot.Height=Math.Clamp(h,100,255);
            robot.Margin=new Padding(6,12+Math.Max(0,h-255)/2,0,0);robot.Width=205;
        }
        _menu.SizeChanged+=(_,_)=>RobotBoyut();daralt.Click+=(_,_)=>RobotBoyut();RobotBoyut();
        Shown += async (_, _) =>
        {
            if(Tercih.Dar || ClientSize.Width<1100) Daralt();
            if (yonetici) _sayfalar.Goster("Genel bakış", () => new YurtOperasyonFormu(oturum,ArizaFiltre));
            else _sayfalar.Goster("Ana sayfa", () => new YurtOgrenciAnaSayfa(oturum,YeniAriza,Arizalar,Bildirimler,OgrenciFiltre));
            await BildirimSayisi(); if (!IsDisposed) { _timer.Interval=Tercih.Sure; _timer.Start(); }
        };
        _timer.Tick += async (_, _) => { _timer.Interval=Tercih.Sure;
            if (!Tercih.Uygun(this)) return;
            var sayfa=_sayfalar.AktifSayfa;
            if(sayfa!=null && Tercih.Uygun(sayfa))sayfa.OtomatikGuncelle();
            await BildirimSayisi(); };
        Disposed += (_, _) => _timer.Dispose();
    }

    internal void SureAyarla()=>_timer.Interval=Tercih.Sure;
    private void ArizaFiltre(int durum)
    {
        _sayfalar.Goster("Arıza yönetimi",()=>new YurtArizaListesi(_oturum,true));
        if(_sayfalar.AktifSayfa is YurtArizaListesi f)f.FiltreAc(durum);
    }
    private void YeniAriza()=>_sayfalar.Goster("Arıza bildir",()=>{var f=new ArizaBildirimFormu(_oturum);f.SayfaTamamlandi+=(_,_)=>Arizalar();return f;});
    private void Arizalar()=>OgrenciFiltre(0);
    private void OgrenciFiltre(int i){
        _sayfalar.Goster("Arızalarım",()=>new YurtOgrenciArizaKartlari(_oturum));
        if(_sayfalar.AktifSayfa is YurtOgrenciArizaKartlari f)f.FiltreSec(i);
    }
    private void Bildirimler()=>_sayfalar.Goster("Bildirimler",()=>{var f=new YurtBildirimKartlari(_oturum);f.SayacDegisti+=n=>{_okunmamis=n;BildirimYaz();};return f;});

    private SimpleButton Ekle(string ad, string simge, Func<YurtFormu> fabrika)
    {
        var b = new YdButon { Text = simge + "  " + ad, Size = new Size(212, 46), Tag = YurtTema.YanButon, Margin = new Padding(3, 3, 3, 3), ToolTip = ad };
        string ikon=ad switch {
            "Yapay zekâ asistanı"=>"\uE945",
            "Genel bakış"=>"\uECA5","Ana sayfa"=>"\uE80F","Arıza bildir"=>"\uE710",
            "Arıza yönetimi" or "Arızalarım"=>"\uE8FD","Bloklar ve odalar"=>"\uE80F",
            "Öğrenciler"=>"\uE716","Profilim"=>"\uE77B","Teknik personel"=>"\uE90F",
            "Raporlar"=>"\uE9D2","Bildirimler"=>"\uEA8F","Ayarlar"=>"\uE713",_=>"\uE897"};
        Tercih.Simge(b,ikon,Color.White);
        b.Text=ad;b.AccessibleName=ad;
        b.Click += (_, _) => _sayfalar.Goster(ad, fabrika);
        _menu.Controls.Add(b); _menuButonlari.Add((b, ad, simge)); _sayfalar.MenuEkle(ad, b);
        return b;
    }

    private void BildirimYaz()
    {
        if (IsDisposed) return;
        string adet = _okunmamis is > 0 ? " (" + _okunmamis + ")" : "";
        _bildirim.Text = _dar ? "" : "Bildirimler" + adet;
        _bildirim.ToolTip = "Bildirimler" + adet;
    }
    private async Task BildirimSayisi()
    {
        if (_bildirimYukleniyor || IsDisposed) return;
        _bildirimYukleniyor = true;
        try
        {
            var veri = await YurtVeriApi.Getir<BildirimSayisi>(_oturum,"api/bildirim/okunmamis-sayisi");
            if (IsDisposed) return;
            _okunmamis = veri.Sayi; BildirimYaz();
        }
        catch { /* Bağlantı kesilirse son doğrulanmış sayı korunur. */ }
        finally { _bildirimYukleniyor = false; }
    }
}

internal sealed class TeknikPanel:YurtFormu
{
    internal sealed record Is(int Id,string Baslik,string Aciklama,string Oda,ArizaDurumu Durum,Oncelik Oncelik,DateTime OlusturmaTarihi,string Kategori,string? CozumAciklamasi);
    readonly OturumBilgisi _oturum;
    readonly YurtKartAkisi _akis=new();
    readonly Label _ozet=YurtModern.Metin("",11,true);
    readonly TextEdit _ara=new(){Width=270};
    readonly CheckBox _acil=new(){Text="Yalnız acil",Width=132,Height=40};
    readonly System.Windows.Forms.ComboBox _filtre=new(){Width=230,DropDownStyle=ComboBoxStyle.DropDownList};
    List<Is> _veri=new();
    bool _mesgul;
    internal TeknikPanel(OturumBilgisi oturum)
    {
        _oturum=oturum;Text="YurtDestek  |  Teknik ekip";WindowState=FormWindowState.Maximized;MinimumSize=new Size(850,600);
        var p=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,Padding=new Padding(22)};
        foreach(int h in new[]{100,49,58})p.RowStyles.Add(new RowStyle(SizeType.Absolute,h));
        p.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        var bas=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Margin=Padding.Empty};
        bas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));bas.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,308));
        bas.Controls.Add(new MorBaslik("Teknik servis   ·   "+oturum.AdSoyad,"Görevleri takip et, işlemleri kaydet ve çözümü bildir.","tamir"),0,0);
        var hesap=YurtModern.Araclar();
        var tema=YurtTema.TemaButonu();tema.Size=new Size(296,42);hesap.Controls.Add(tema);
        hesap.Controls.Add(YurtModern.Buton("Profilim",async ()=>{
            try{
                var profil=await YurtVeriApi.Getir<TeknikBilgi>(_oturum,"api/teknik/profil");
                if(!IsDisposed)Profil(profil);
            }catch{if(!IsDisposed)XtraMessageBox.Show("Profil alınamadı.");}
        },false,145));
        hesap.Controls.Add(YurtModern.Buton("Çıkış yap",()=>DialogResult=DialogResult.OK,false,145));
        bas.Controls.Add(hesap,1,0);p.Controls.Add(bas,0,0);p.Controls.Add(_ozet,0,1);
        var arac=YurtModern.Araclar();
        _filtre.Items.AddRange(new[]{"Görevlerim","Üstlenebileceğim işler","Tamamlananlar","Yeni atananlar","İşlemdekiler"});
        _filtre.SelectedIndex=0;_filtre.SelectedIndexChanged+=(_,_)=>Ciz();
        _ara.Properties.NullValuePrompt="Görev no, oda veya başlık";
        _ara.Properties.AutoHeight=false;_ara.Height=40;
        _ara.EditValueChanged+=(_,_)=>Ciz();_acil.CheckedChanged+=(_,_)=>Ciz();
        arac.Controls.Add(new Alan7(_filtre,255,"\uE71C"));arac.Controls.Add(new Alan7(_ara,305,"\uE721"));arac.Controls.Add(new Alan7(_acil,137,""));
        arac.Controls.Add(YurtModern.Buton("Temizle",()=>{_ara.Text="";_acil.Checked=false;_filtre.SelectedIndex=0;},false,116));
        p.Controls.Add(arac,0,2);p.Controls.Add(_akis,0,3);Controls.Add(p);
        var timer=new System.Windows.Forms.Timer{Interval=Tercih.Sure};
        timer.Tick+=async(_,_)=>{if(Tercih.Uygun(this)&&!_filtre.DroppedDown)await Yukle();};
        Shown+=async(_,_)=>{await Yukle();if(!IsDisposed)timer.Start();};Disposed+=(_,_)=>timer.Dispose();
    }
    async Task Yukle()
    {
        if(_mesgul||IsDisposed)return;_mesgul=true;
        try{
            var v=await YonetimApiClient.ListeleAsync<Is>(_oturum,"api/teknik");
            if(!IsDisposed && (_akis.Controls.Count==0||!v.SequenceEqual(_veri)||_ozet.Text.StartsWith("Bağlantı"))){_veri=v;Ciz();}
        }catch{if(!IsDisposed)_ozet.Text="Bağlantı kurulamadı. Oturumunuzu kontrol edin.";}
        finally{_mesgul=false;}
    }
    string Sayilar()=>$"Atanan  {_veri.Count(x=>x.Durum==ArizaDurumu.PersonelAtandi)}     •     İşlemde  {_veri.Count(x=>x.Durum==ArizaDurumu.Islemde)}     •     Tamamlanan  {_veri.Count(x=>x.Durum is ArizaDurumu.Cozuldu or ArizaDurumu.Kapatildi)}";
    void Profil(TeknikBilgi bilgi)
    {
        using var f=Pencere("Profilim",350);
        var p=YurtModern.Kart(5,106,46,46,50,54);
        p.Controls.Add(new MorBaslik(_oturum.AdSoyad,bilgi.UzmanlikAlani,"profil"),0,0);
        p.Controls.Add(Alan7.Bilgi("\uE717","Telefon",bilgi.Telefon,1),0,1);
        var durum=Alan7.Bilgi("\uE823","Müsaitlik",bilgi.MusaitMi?"Müsait":"Meşgul",bilgi.MusaitMi?2:3);
        p.Controls.Add(durum,0,2);p.Controls.Add(YurtModern.Metin(Sayilar(),10,true),0,3);
        p.Controls.Add(YurtModern.Buton("Kapat",()=>f.Close()),0,4);f.Controls.Add(p);f.ShowDialog(this);
    }
    static YurtFormu Pencere(string ad,int h)=>new(){Text="YurtDestek  |  "+ad,StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(680,h),MinimumSize=new Size(620,h+36),MinimizeBox=false,MaximizeBox=false};
    static string Eylem(Is x)=>x.Durum switch{ArizaDurumu.Inceleniyor=>"Üstlen",ArizaDurumu.PersonelAtandi=>"İşe başla",_=>"Çözüldü"};
    static string Bilgi(Is x)=>$"{x.Kategori}    •    {YurtModern.Tarih(x.OlusturmaTarihi)}";
    void Ciz()
    {
        string ara=_ara.Text.Trim();
        var sonuc=_veri.Where(x=>_filtre.SelectedIndex switch{
            0=>x.Durum is ArizaDurumu.PersonelAtandi or ArizaDurumu.Islemde,
            1=>x.Durum==ArizaDurumu.Inceleniyor,3=>x.Durum==ArizaDurumu.PersonelAtandi,4=>x.Durum==ArizaDurumu.Islemde,
            _=>x.Durum is ArizaDurumu.Cozuldu or ArizaDurumu.Kapatildi})
            .Where(x=>(!_acil.Checked||x.Oncelik==Oncelik.Acil)&&$"#{x.Id} {x.Oda} {x.Baslik} {x.Kategori}".Contains(ara,StringComparison.CurrentCultureIgnoreCase))
            .OrderByDescending(x=>x.Oncelik).ThenBy(x=>x.OlusturmaTarihi).ToList();
        _ozet.Text=Sayilar()+"      |      Gösterilen  "+sonuc.Count;
        _akis.SuspendLayout();_akis.Temizle();
        foreach(var x in sonuc){
            var k=YurtModern.Kart(3,38,36,52);k.Padding=new Padding(18,10,14,10);k.AccessibleDescription="vurgu";
            k.Controls.Add(YurtModern.Metin($"#{x.Id}   ·   {x.Oda}    {x.Baslik}",14,true),0,0);
            k.Controls.Add(YurtModern.Metin(Bilgi(x)+"    •    "+x.Aciklama,10,false,true),0,1);
            var alt=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=3,RowCount=1,Margin=Padding.Empty};
            alt.RowStyles.Add(new RowStyle(SizeType.Percent,100));foreach(int w in new[]{202,152})alt.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,w));
            alt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            var durum=YurtModern.Metin(YurtTema.DurumMetni(x.Durum),11,true);durum.Tag=YurtModern.DurumTag(x.Durum);
            var oncelik=YurtModern.Metin(YurtTema.OncelikMetni(x.Oncelik),11,true);
            oncelik.Tag=x.Oncelik switch{Oncelik.Acil=>YurtTema.KirmiziDeger,Oncelik.Yuksek=>YurtTema.TuruncuDeger,_=>YurtTema.Soluk};
            alt.Controls.Add(durum,0,0);alt.Controls.Add(oncelik,1,0);
            var islemler=YurtModern.Araclar();islemler.FlowDirection=FlowDirection.RightToLeft;
            if(_filtre.SelectedIndex!=2)islemler.Controls.Add(YurtModern.Buton(Eylem(x),()=>_=Ac(x,true),true,156));
            islemler.Controls.Add(YurtModern.Buton("Detay",()=>_=Ac(x,false),false,128));
            alt.Controls.Add(islemler,2,0);k.Controls.Add(alt,0,2);_akis.Ekle(k,152);
        }
        if(sonuc.Count==0)_akis.Ekle(YurtModern.Metin("Bu seçimde görev bulunamadı. Aramayı veya filtreyi değiştirin."),60);
        _akis.ResumeLayout(true);YurtTema.Uygula(this);
    }
    async Task Ac(Is x,bool degistir)
    {
        if(_mesgul)return;
        _mesgul=true;
        try{
            using var f=Pencere(degistir?"Görev güncelle":"Görev detayı",510);
            var p=YurtModern.Kart(6,104,44,116,38,96,54);
            p.Controls.Add(new MorBaslik($"#{x.Id}  ·  {x.Oda}    {x.Baslik}",Bilgi(x),"tamir"),0,0);
            p.Controls.Add(YurtModern.Metin(YurtTema.DurumMetni(x.Durum)+"    •    Öncelik   "+YurtTema.OncelikMetni(x.Oncelik),11,true),0,1);
            var aciklama=new MemoEdit{Dock=DockStyle.Fill,Text=x.Aciklama};aciklama.Properties.ReadOnly=true;p.Controls.Add(aciklama,0,2);
            var notAlani=new MemoEdit{Dock=DockStyle.Fill};notAlani.Properties.MaxLength=4000;
            if(degistir){
                p.Controls.Add(YurtModern.Metin("İşlem notu (isteğe bağlı)",11,true),0,3);
                p.Controls.Add(notAlani,0,4);
            }else{
                p.Controls.Add(YurtModern.Metin("Çözüm notu",11,true),0,3);
                notAlani.Text=string.IsNullOrWhiteSpace(x.CozumAciklamasi)?"Henüz çözüm notu eklenmemiş.":x.CozumAciklamasi;
                notAlani.Properties.ReadOnly=true;p.Controls.Add(notAlani,0,4);
            }
            var bar=YurtModern.Araclar();bar.FlowDirection=FlowDirection.RightToLeft;
            if(degistir)bar.Controls.Add(YurtModern.Buton(Eylem(x),()=>f.DialogResult=DialogResult.OK,true,178));
            bar.Controls.Add(YurtModern.Buton(degistir?"Vazgeç":"Kapat",()=>f.DialogResult=DialogResult.Cancel));
            p.Controls.Add(bar,0,5);f.Controls.Add(p);
            if(f.ShowDialog(this)!=DialogResult.OK || !degistir)return;
            int durum=(int)x.Durum+1;
            await YonetimApiClient.IslemAsync(_oturum,System.Net.Http.HttpMethod.Put,"api/teknik/"+x.Id,new{Durum=durum,Aciklama=notAlani.Text});
            if(!IsDisposed)_filtre.SelectedIndex=durum==5?2:0;
        }catch{if(!IsDisposed)XtraMessageBox.Show("İşlem gerçekleştirilemedi. Görevin güncel durumunu kontrol edin.");}
        finally{_mesgul=false;}
        await Yukle();
    }
}

internal sealed class DestekSohbet:YurtFormu
{
    readonly OturumBilgisi _o;
    readonly YurtKartAkisi _akis=new();
    readonly TextEdit _girdi=new();
    bool _mesgul;
    internal DestekSohbet(OturumBilgisi o)
    {
        _o=o;
        var p=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=5,Padding=new Padding(22)};
        foreach(int h in new[]{106,38,62})p.RowStyles.Add(new RowStyle(SizeType.Absolute,h));
        p.RowStyles.Add(new RowStyle(SizeType.Percent,100));p.RowStyles.Add(new RowStyle(SizeType.Absolute,60));
        p.Controls.Add(YdCiz.Baslik("Yapay Zekâ Asistanı","Arızalar hakkında konuşalım. Nereden başlayalım?",true),0,0);
        p.Controls.Add(YurtModern.Metin("Durum sorguları kayıtlarınızdan yanıtlanır. Öneriler tahmindir. Asistan kayıt oluşturmaz.",10,false,true),0,1);
        var a=YurtModern.Araclar();a.WrapContents=true;
        a.SizeChanged+=(_,_)=>{int h=a.Width<720?104:62;if(p.RowStyles[2].Height!=h)p.RowStyles[2].Height=h;};
        foreach(string sec in new[]{"Son arızam","Açık arızalar","Nasıl bildiririm?",o.Rol=="Ogrenci"?"Musluk akıtıyor":"Acil arızalar"})
            a.Controls.Add(YurtModern.Buton(sec,()=>_ = Sor(sec),false,174));
        p.Controls.Add(a,0,2);p.Controls.Add(_akis,0,3);
        var alt=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1};
        alt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));alt.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,150));
        alt.RowStyles.Add(new RowStyle(SizeType.Percent,100));alt.Margin=Padding.Empty;
        _girdi.Properties.NullValuePrompt="Mesaj yazın veya #12 gibi bir takip numarası girin…";_girdi.Properties.AutoHeight=false;_girdi.Dock=DockStyle.Fill;_girdi.Properties.MaxLength=500;
        _girdi.KeyDown+=(_,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;_ = Sor(_girdi.Text);}};
        var kutu=new Panel{Dock=DockStyle.Fill,Tag=YurtTema.Kart,Padding=new Padding(14,5,12,5)};
        _girdi.Properties.BorderStyle=DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        kutu.Controls.Add(_girdi);alt.Controls.Add(kutu,0,0);var gonder=YurtModern.Buton("Gönder",()=>_ = Sor(_girdi.Text),true,140);gonder.Dock=DockStyle.Fill;alt.Controls.Add(gonder,1,0);
        p.Controls.Add(alt,0,4);Controls.Add(p);
        Mesaj("Merhaba "+o.AdSoyad+"! Son arızanızın durumunu sorabilir"+(o.Rol=="Ogrenci"?" veya kategori ve öncelik önerisi için sorunu anlatabilirsiniz.":" ya da acil işlerin sayısını öğrenebilirsiniz."),false);
    }
    void Mesaj(string yazi,bool ben)
    {
        if(IsDisposed)return;
        var k=new SohbetSatiri(yazi,ben);
        _akis.Ekle(k,k.Yukseklik(_akis.Width-32));_akis.PerformLayout();
        if(_akis.IsHandleCreated)_akis.ScrollControlIntoView(k);
    }
    private int? _sonNo;
    async Task Sor(string soru)
    {
        soru=soru.Trim();if(_mesgul||soru.Length==0)return;
        _mesgul=true;_girdi.Text="";Mesaj(soru,true);
        try{Mesaj(await Yanit(soru),false);}
        catch{Mesaj("Verilere ulaşamadım. Bağlantınızı ve oturumunuzu kontrol edin.",false);}
        finally{_mesgul=false;if(!IsDisposed)_girdi.Focus();}
    }
    async Task<string> Yanit(string soru)
    {
        var s=soru.ToLower(System.Globalization.CultureInfo.GetCultureInfo("tr-TR")).Replace('ı','i').Replace('ç','c').Replace('ş','s').Replace('ö','o').Replace('ü','u').Replace('ğ','g');
        if(s.StartsWith("tesekkur")||s.StartsWith("sag ol"))return "Rica ederim! Başka bir arızaya da bakabiliriz.";
        if(s is "selam" or "merhaba" or "gunaydin")return "Merhaba! Son arızanın durumuna mı bakalım, yoksa açık kayıtları mı listeleyeyim?";
        if(s.Contains("nasil")||s.Contains("yardim"))return _o.Rol=="Ogrenci"?"Arıza bildir sayfasında başlık ve açıklama girin. Öneriyi kontrol edin, isterseniz fotoğraf ekleyin ve Arıza Bildirimini Gönder düğmesine basın.":"Arıza yönetiminden kaydı seçin. Yönet ile inceleme, atama ve çözüm adımlarına ulaşın.";
        string Bilgi(ArizaApiKaydi x)=>$"#{x.Id}  ·  {x.Baslik}  ·  {YurtTema.DurumMetni(x.Durum)}";
        string Anlat(ArizaApiKaydi x){
            _sonNo=x.Id;
            string detay=x.Durum switch{
                ArizaDurumu.Bildirildi=>"Bildirim alındı. Henüz incelemeye geçilmedi.",
                ArizaDurumu.Inceleniyor=>"Yurt yönetimi kaydı inceliyor.",
                ArizaDurumu.PersonelAtandi=>"Teknik ekip görevlendirildi.",
                ArizaDurumu.Islemde=>"Teknik ekip bu arıza üzerinde çalışıyor.",
                ArizaDurumu.Cozuldu or ArizaDurumu.Kapatildi=>x.CozumAciklamasi??"Onarım tamamlanmış görünüyor.",
                _=>"Güncel durumu yukarıda görebilirsin."};
            return Bilgi(x)+"\n"+detay+"\nÖncelik · "+YurtTema.OncelikMetni(x.Oncelik)+(string.IsNullOrWhiteSpace(x.PersonelAdSoyad)?"":"\nGörevli · "+x.PersonelAdSoyad);
        }
        var no=System.Text.RegularExpressions.Regex.Match(s,@"(?:#|arz-?|takip\s*|^)(\d{1,9})\b");
        bool devam=s.Contains("kim")||s.Contains("ne zaman")||s.Contains("onceligi")||s.Contains("bunun")||s.Contains("detay")||s.Contains("gorevli");
        if(no.Success||devam){
            if(!no.Success && !_sonNo.HasValue)return "Hangi kayıt için soruyorsun? Takip numarasını #12 biçiminde yazabilirsin.";
            try{
                var x=await ArizaDetayApiClient.ArizaGetirAsync(_o,no.Success?int.Parse(no.Groups[1].Value):_sonNo.GetValueOrDefault());
                _sonNo=x.Id;
                if(s.Contains("ne zaman"))return $"#{x.Id} kaydı {YurtModern.Tarih(x.OlusturmaTarihi)} tarihinde açıldı. "+(x.CozulmeTarihi.HasValue?YurtModern.Tarih(x.CozulmeTarihi.Value)+" tarihinde çözüldü.":"Kesin çözüm saati görünmüyor.");
                if(s.Contains("kim")||s.Contains("gorevli"))return $"#{x.Id} · "+(string.IsNullOrWhiteSpace(x.PersonelAdSoyad)?"Kayıtta görevli bilgisi görünmüyor.":"Görevli personel "+x.PersonelAdSoyad+".");
                return Anlat(x);
            }catch{return "Bu kayda ulaşamadım. Takip numarasını kontrol edebilir misin?";}
        }
        if(s.Contains("durum")||s.Contains("acik")||s.Contains("son ariza")||s.Contains("kac")||s.Contains("acil ariza")||s.Contains("bekleyen")||s.Contains("cozul")){
            int filtre=s.Contains("acil")?4:s.Contains("acik")?1:s.Contains("bekleyen")?7:s.Contains("cozul")?3:0;
            var v=await ArizaApiClient.SayfaAsync(_o,0,filtre,0,2,"","","","",CancellationToken.None,25);
            if(v.Kayitlar.Count==0)return "Bu seçime uyan arıza kaydı yok.";
            if(s.Contains("son ariza")||s.Contains("durum"))return Anlat(v.Kayitlar[0]);
            _sonNo=null;
            return $"{v.FiltreliToplam} kayıt var. En son kayıtlar\n"+string.Join("\n",v.Kayitlar.Take(3).Select(Bilgi));
        }
        if(s.Contains("merhaba")||s=="selam"||_o.Rol!="Ogrenci")return "Son arızam, açık arızalar veya #12 gibi bir takip numarası yazabilirsiniz.";
        var k=await ArizaBildirimApiClient.KategoriTahminAsync(_o,soru[..Math.Min(190,soru.Length)],soru);
        var on=await ArizaBildirimApiClient.OncelikTahminAsync(_o,soru[..Math.Min(190,soru.Length)],soru);
        return $"Kategori önerisi · {k.Kategori??"Belirlenemedi"}\nÖncelik · {on.Oncelik}   {on.Gerekce}\nKaydetmeden önce Arıza bildir sayfasında seçimleri kontrol edin.";
    }
}

internal sealed record TeknikBilgi(string UzmanlikAlani,string Telefon,bool MusaitMi);

internal sealed class SohbetSatiri:Control
{
    readonly string _yazi;
    readonly bool _ben;
    readonly string _saat=DateTime.Now.ToString("HH:mm");
    readonly Font _font=new("Segoe UI",11);
    int _en;
    internal SohbetSatiri(string yazi,bool ben){
        _yazi=yazi;_ben=ben;DoubleBuffered=true;ResizeRedraw=true;
        AccessibleName=(ben?"Siz":"Asistan")+" "+_saat+" "+yazi;
        SizeChanged+=(_,_)=>Boyut();Boyut();
    }
    const TextFormatFlags Bicim=TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix|TextFormatFlags.TextBoxControl;
    void Boyut(){
        int w=Math.Clamp(Width*68/100,130,740);
        var s=TextRenderer.MeasureText(_yazi,_font,new Size(w,30000),Bicim);
        _en=Math.Min(w,Math.Max(s.Width,96))+40;
        int h=Math.Max(78,s.Height+56);if(Height!=h)Height=h;
    }
    internal int Yukseklik(int w){Width=Math.Max(200,w);Boyut();return Height;}
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.Clear(YurtTema.Zemin);g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        int x=_ben?Width-_en-10:66;
        if(!_ben){
            using var p=YdCiz.Yol(new Rectangle(6,4,48,48),24);var a=g.Save();g.SetClip(p);
            g.DrawImage(YdCiz.Resim("kafa"),6,4,48,48);g.Restore(a);
        }
        YdCiz.Kutu(g,new Rectangle(x,2,_en,Height-30),17,_ben?YurtTema.Vurgu:YurtTema.Yuzey,_ben?YurtTema.Vurgu:YurtTema.Cizgi);
        var state=g.Save();g.SetClip(new Rectangle(x+10,4,_en-20,Height-34));
        TextRenderer.DrawText(g,_yazi,_font,new Rectangle(x+18,15,_en-36,Height-52),_ben?Color.White:YurtTema.Metin,Bicim|TextFormatFlags.PreserveGraphicsClipping);
        g.Restore(state);
        YdCiz.Yazi(g,(_ben?"Sen":"Asistan")+"  ·  "+_saat,new Rectangle(_ben?Width-123:x,Height-26,123,24),9,YurtTema.Ikincil);
    }
    protected override void Dispose(bool disposing){if(disposing)_font.Dispose();base.Dispose(disposing);}
}
