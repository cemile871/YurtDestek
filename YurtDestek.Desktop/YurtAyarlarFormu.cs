using System.IO;
using System.Drawing;
using System.Windows.Forms;
using DevExpress.XtraEditors;

namespace YurtDestek.Desktop;

internal sealed class YurtAyarlarFormu : YurtFormu
{
    internal YurtAyarlarFormu(OturumBilgisi oturum,bool yonetici)
    {
        Text="Ayarlar";
        var p=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,Padding=new Padding(24)};
        p.RowStyles.Add(new RowStyle(SizeType.Absolute,58));p.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        p.Controls.Add(YurtModern.Metin("Ayarlar",25,true),0,0);
        var akis=new YurtKartAkisi();p.Controls.Add(akis,0,1);Controls.Add(p);
        var tema=YurtModern.Kart(3,36,38);
        tema.Controls.Add(YurtModern.Metin("Görünüm",16,true),0,0);
        tema.Controls.Add(YurtModern.Metin("Açık veya koyu tema. Tercihiniz bu bilgisayarda saklanır."),0,1);
        var t=YurtTema.TemaButonu();t.Dock=DockStyle.Left;t.Width=190;tema.Controls.Add(t,0,2);akis.Ekle(tema,156);
        void Secenek(string ad,string aciklama,string[] degerler,int sira,Action<int> kaydet)
        {
            var k=YurtModern.Kart(3,35,36,56);
            k.Controls.Add(YurtModern.Metin(ad,15,true),0,0);
            k.Controls.Add(YurtModern.Metin(aciklama,10,false,true),0,1);
            var grup=YurtModern.Araclar();grup.WrapContents=false;
            void Vurgula(){
                for(int j=0;j<grup.Controls.Count;j++){
                    var b=grup.Controls[j];b.Tag=j==sira?YurtTema.AnaButon:null;
                    b.Text=(j==sira?"✓  ":"")+degerler[j];b.AccessibleName=b.Text;b.Invalidate();
                }
            }
            for(int j=0;j<degerler.Length;j++){
                int i=j;var b=YurtModern.Buton(degerler[i],()=>{
                    if(i==sira)return;
                    sira=i;kaydet(i);Tercih.Yaz();Vurgula();YurtTema.Uygula(this);
                },false,degerler.Length>2?139:235);grup.Controls.Add(b);
            }
            Vurgula();k.Controls.Add(grup,0,2);akis.Ekle(k,168);
        }
        Secenek("Otomatik güncelleme","Açık liste ve bildirim sayacı güncellenir. Form doldururken bilgileriniz korunur.",
            new[]{"30 saniye","1 dakika","2 dakika","5 dakika"},Tercih.Aralik,i=>Tercih.Aralik=i);
        Secenek("Başlangıç menüsü","Bir sonraki girişte uygulanır. Küçük pencerelerde menü dar açılır.",
            new[]{"Simge ve metin","Yalnızca simgeler"},Tercih.Dar?1:0,i=>Tercih.Dar=i==1);
        if(yonetici) Secenek("Tablo satırları","Öğrenci, oda, personel ve arıza listelerinde satır yüksekliğini seçin.",
            new[]{"Rahat","Sıkı"},Tercih.Kompakt?1:0,i=>Tercih.Kompakt=i==1);
        else Secenek("Bildirim filtresi","Bildirimler sayfası ilk açıldığında gösterilecek kayıtları seçin.",
            new[]{"Tüm bildirimler","Yalnızca okunmamış"},Tercih.Okunmamis?1:0,i=>Tercih.Okunmamis=i==1);
        if(!yonetici)
        {
            var kart=YurtModern.Kart(3,36,44);kart.Controls.Add(YurtModern.Metin("Hesap güvenliği",16,true),0,0);
            kart.Controls.Add(YurtModern.Metin("Kayıtlı telefonunuzla doğrulama yaparak şifrenizi yenileyin."),0,1);
            var b=YurtModern.Buton("Şifreyi değiştir",()=>{using var f=new HesapKurtarmaFormu(false);f.ShowDialog(this);},true,180);b.Dock=DockStyle.Left;
            kart.Controls.Add(b,0,2);akis.Ekle(kart,168);
        }
    }
}

internal sealed class YurtProfilFormu : YurtFormu
{
    private readonly OturumBilgisi _oturum;private readonly YurtKartAkisi _akis=new();
    internal YurtProfilFormu(OturumBilgisi oturum)
    {
        _oturum=oturum;Text="Profilim";
        var p=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,Padding=new Padding(24)};
        p.RowStyles.Add(new RowStyle(SizeType.Absolute,58));p.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        p.Controls.Add(YurtModern.Metin("Profilim",25,true),0,0);p.Controls.Add(_akis,0,1);Controls.Add(p);
        Shown+=async(_,_)=>await Yukle();
    }
    internal override async void SayfaYenidenAcildi()=>await Yukle();
    private async Task Yukle()
    {
        if(IsDisposed)return;_akis.Temizle();_akis.Ekle(YurtModern.Metin("Bilgiler yükleniyor…"),48);
        try
        {
            var v=await YurtVeriApi.Getir<ProfilVerisi>(_oturum,"api/hesap/ben");if(IsDisposed)return;_akis.Temizle();
            _akis.Ekle(new MorBaslik(_oturum.AdSoyad,"Öğrenci   •   "+v.OgrenciNumarasi,"profil"),134);
            var k=YurtModern.Kart(4,46,54,54,54);
            k.Controls.Add(YurtModern.Metin("İletişim ve hesap",16,true),0,0);
            k.Controls.Add(Alan7.Bilgi("\uE77B","Öğrenci numarası",v.OgrenciNumarasi??v.KullaniciAdi),0,1);
            k.Controls.Add(Alan7.Bilgi("\uE717","Telefon",v.Telefon??v.TelefonMaskesi??"Tanımlanmamış",1),0,2);
            k.Controls.Add(Alan7.Bilgi("\uE72E","Hesap durumu",v.HesapEtkinMi==true?"Etkin":"Doğrulama bekliyor",v.HesapEtkinMi==true?2:3),0,3);
            _akis.Ekle(k,246);
            var o=YurtModern.Kart(4,46,54,54,54);
            o.Controls.Add(YurtModern.Metin("Konaklama bilgileri",16,true),0,0);
            o.Controls.Add(Alan7.Bilgi("\uE80F","Blok / oda",(v.Blok??"—")+"-"+(v.OdaNumarasi??"—")),0,1);
            o.Controls.Add(Alan7.Bilgi("\uE74A","Kat",v.Kat?.ToString()??"—",1),0,2);
            o.Controls.Add(Alan7.Bilgi("\uE7B1","Yatak",v.YatakNumarasi?.ToString()??"Atanmamış",2),0,3);
            _akis.Ekle(o,246);
            _akis.Ekle(YurtModern.Metin("Bilgilerinizde hata varsa yurt yönetimine başvurun.",12),55);YurtTema.Uygula(this);
        }
        catch{if(!IsDisposed){_akis.Temizle();_akis.Ekle(YurtModern.Metin("Profil alınamadı. Bağlantınızı kontrol edin."),50);_akis.Ekle(YurtModern.Buton("Tekrar dene",()=>_ = Yukle()),45);YurtTema.Uygula(this);}}
    }
}

internal sealed class YurtYardimFormu:YurtFormu
{
    internal YurtYardimFormu(bool yonetici)
    {
        var p=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,Padding=new Padding(24)};
        p.RowStyles.Add(new RowStyle(SizeType.Absolute,58));p.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        p.Controls.Add(YurtModern.Metin("Yardım",25,true),0,0);var akis=new YurtKartAkisi();p.Controls.Add(akis,0,1);Controls.Add(p);
        akis.Ekle(new MorBaslik("Nasıl yardımcı olabiliriz?","Arama kutusuna konu veya işlem adı yazın.","robot"),124);
        var ara=new TextEdit();ara.Properties.AutoHeight=false;ara.Properties.NullValuePrompt="Yardımda ara…";akis.Ekle(new Alan7(ara,360,"\uE721"),48);
        var bilgi=yonetici?new[]{("Arıza yönetimi","Genel bakıştan öncelikli kayıtları açabilir, arızaları filtreleyebilir ve personel atayabilirsiniz."),("Öğrenci ve oda yönetimi","Satıra tıklayarak seçim yapın. Sağdaki Düzenle ve Arıza geçmişi düğmelerini kullanın."),("Raporlar","Tarih aralığı seçin. PDF veya Excel ile ilgili bölümü dışa aktarın.")}:new[]{("Arıza bildir","Başlık ve açıklama yazın. Kategori ve önceliği kontrol edin; isterseniz üç fotoğraf ekleyin."),("Arıza takibi","Arızalarım ekranında detay, işlem geçmişi ve uygun işlemleri görüntüleyin."),("Hesap ve konaklama","Profilinizdeki oda, yatak veya hesap bilgilerinde hata varsa yurt yönetimine başvurun.")};
        var ek=yonetici?new[]{
            ("Teknik personel hesabı","Teknik personelden bir satır seçin. Giriş hesabı ile bir şifre belirleyin. Giriş adını personelle güvenli şekilde paylaşın."),
            ("Atama ve iş yükü","İncelemeye alındığında uygun ekip aranır. Genel bakıştan Personel iş yükü seçeneğiyle dağılımı izleyin."),
            ("Öncelikli işler","Acil ve 48 saati aşan kartlarını seçerek tüm eşleşmeleri açın. Genel bakış en fazla altı örnek gösterir."),
            ("Arıza geçmişi","Öğrenci veya oda satırında Arıza geçmişi düğmesine basın. Oda geçmişi o odada yapılmış tüm bildirimleri kapsar.")}:
            new[]{("Fotoğraflar","En fazla üç JPG veya PNG dosyası seçin. Her biri en fazla 5 MB olmalı. Özel bilgiler içeren fotoğraf yüklemeyin."),
            ("Yanlış kategori önerilirse","Öneriyi elle değiştirebilirsiniz. Dört öncelikten birini seçin ve gönderimden önce kontrol edin."),
            ("Sorunum devam ediyor","Arızalarım üzerinden kaydı açın. İşlemler menüsünde durum uygunsa tekrar açın veya çözümü değerlendirin."),
            ("Şifremi unuttum","Giriş ekranında Şifremi unuttum bağlantısını kullanın. Telefon numaranız değiştiyse yönetime başvurun.")};
        var liste=bilgi.Concat(ek).Concat(new[]{
            ("✦  Asistan","Son arızam veya açık arızalar yazın. Tek bir kayıt için #12 gibi takip numarası girin. Asistan sizin yerinize kayıt göndermez."),
            ("Görünüm ve güncelleme","Ayarlar üzerinden tema ve güncelleme aralığını seçin. Sol üstteki menü simgesi alanı genişletir."),
            ("Bildirimler","Okunmamış filtresiyle yeni mesajlara ulaşın. Arızayı görüntüle düğmesi ilgili kaydı açar.")}).ToArray();
        var kartlar=new List<(Control Kart,string Metin)>();
        foreach(var x in liste){var k=YurtModern.Kart(2,36);var b=YurtModern.Metin(x.Item1,14,true);b.Tag=YurtTema.MaviDeger;k.Controls.Add(b,0,0);k.Controls.Add(YurtModern.Metin(x.Item2,11),0,1);akis.Ekle(k,144);kartlar.Add((k,x.Item1+" "+x.Item2));}
        var bos=YurtModern.Metin("Eşleşen konu yok. Daha kısa bir sözcük deneyin.");akis.Ekle(bos,52);bos.Visible=false;
        ara.EditValueChanged+=(_,_)=>{
            int say=0;foreach(var x in kartlar){bool ok=x.Metin.Contains(ara.Text.Trim(),StringComparison.CurrentCultureIgnoreCase);x.Kart.Visible=ok;if(ok)say++;}
            bos.Visible=say==0;
        };
    }
}

internal static class Tercih
{
    private static readonly string Dosya=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"YurtDestek","gorunum-v2.txt");
    internal static int Aralik=1;
    internal static bool Dar,Kompakt,Okunmamis;
    internal static int Sure=>new[]{30000,60000,120000,300000}[Aralik];
    static Tercih()
    {
        try {
            var a=File.ReadAllLines(Dosya);
            if(a.Length==4 && int.TryParse(a[0],out int i)){
                Aralik=Math.Clamp(i,0,3);Dar=a[1]=="1";Kompakt=a[2]=="1";Okunmamis=a[3]=="1";
            }
        } catch(IOException){} catch(UnauthorizedAccessException){}
    }
    internal static void Yaz()
    {
        try {
            Directory.CreateDirectory(Path.GetDirectoryName(Dosya)!);
            File.WriteAllLines(Dosya,new[]{Aralik.ToString(),Dar?"1":"0",Kompakt?"1":"0",Okunmamis?"1":"0"});
            foreach(Form f in Application.OpenForms.Cast<Form>().ToArray())if(f is YurtAnaPencere ana) ana.SureAyarla();
        } catch { XtraMessageBox.Show("Tercih bu oturumda geçerli. Dosyaya kaydedilemedi."); }
    }
    internal static bool Uygun(Form f)
    {
        if(f.IsDisposed || !f.Visible || !f.Enabled || f.TopLevelControl!=Form.ActiveForm || Control.MouseButtons!=MouseButtons.None)return false;
        Control? c=Form.ActiveForm?.ActiveControl;
        while(c is ContainerControl cc && cc.ActiveControl!=null && cc.ActiveControl!=c){
            if(c is BaseEdit)return false;
            c=cc.ActiveControl;
        }
        return c is not (BaseEdit or TextBoxBase or System.Windows.Forms.ComboBox { DroppedDown:true });
    }
    private static readonly Dictionary<(string,int),Bitmap> Resimler=new();
    internal static void Simge(SimpleButton b,string kod,Color renk)
    {
        if(Resimler.TryGetValue((kod,renk.ToArgb()),out var res)){b.ImageOptions.Image=res;return;}
        var bmp=new Bitmap(26,26);
        using var g=Graphics.FromImage(bmp);
        using var font=new Font("Segoe MDL2 Assets",19,FontStyle.Regular,GraphicsUnit.Pixel);
        using var firca=new SolidBrush(renk);
        g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        using var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center};
        g.DrawString(kod,font,firca,new RectangleF(0,0,26,26),fmt);
        b.ImageOptions.Image=bmp;
        g.DrawString(kod,font,firca,new RectangleF(0.7f,0,26,26),fmt);
        Resimler[(kod,renk.ToArgb())]=bmp;
    }
}
