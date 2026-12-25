using DevExpress.XtraEditors;
using System.Drawing;
using System.Net.Http;
using System.Windows.Forms;

namespace YurtDestek.Desktop;

internal static class GirisTuru7
{
    internal static string Kod(int i)=>i switch{0=>"Ogrenci",1=>"Personel",2=>"Yonetici",_=>throw new System.ArgumentOutOfRangeException(nameof(i))};
    internal static bool Uygun(string secim,string? gelen)=>gelen is ("Ogrenci" or "Personel" or "Yonetici") && gelen==secim;
}

public class GirisFormu : YurtFormu
{
    private readonly TextEdit txtKullanici = new();
    private readonly TextEdit txtSifre = new();
    private readonly SimpleButton btnGiris = new YdButon();

    private string _rol="Ogrenci",_giris="Öğrenci girişi";
    private readonly FlowLayoutPanel _roller=new(){Dock=DockStyle.Top,Height=64,WrapContents=false};
    public OturumBilgisi? Oturum { get; private set; }

    public GirisFormu()
    {
        Text = "YurtDestek | Giriş";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(980, 620);
        MinimumSize = new Size(830, 560);

        var ana = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1,
            Margin = new Padding(0)
        };
        ana.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 39));
        ana.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 61));
        ana.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(ana);

        var markaPaneli = new TableLayoutPanel
        {
            Tag = YurtTema.Navigasyon, Dock = DockStyle.Fill,
            ColumnCount = 1, RowCount = 4, Margin = new Padding(0),
            Padding = new Padding(16)
        };
        markaPaneli.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
        markaPaneli.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
        markaPaneli.RowStyles.Add(new RowStyle(SizeType.Absolute, 75));
        markaPaneli.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
        markaPaneli.Controls.Add(YurtTema.Baslik("YurtDestek", 26), 0, 1);
        markaPaneli.Controls.Add(YurtTema.Baslik("Arızanı bildir, çözümü takip et.", 13, true), 0, 2);
        var amblem=new Panel{Dock=DockStyle.Fill};
        amblem.Paint+=(_,e)=>{
            var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.TranslateTransform(10,Math.Max(0,amblem.Height-88));
            using var mint=new Pen(Color.FromArgb(87,222,201),5){LineJoin=System.Drawing.Drawing2D.LineJoin.Round};
            using var beyaz=new Pen(Color.White,5){LineJoin=System.Drawing.Drawing2D.LineJoin.Round};
            g.DrawLines(beyaz,new[]{new Point(3,32),new Point(38,4),new Point(73,32),new Point(73,70),new Point(5,70),new Point(5,32)});
            g.DrawLines(mint,new[]{new Point(21,42),new Point(34,54),new Point(57,30)});
        };
        amblem.Resize+=(_,_)=>amblem.Invalidate();
        markaPaneli.Controls.Add(amblem,0,0);
        var roller=_roller;
        var altMarka=new Panel{Dock=DockStyle.Fill};
        roller.Dock=DockStyle.Top;roller.Height=64;
        altMarka.Controls.Add(roller);
        altMarka.Paint+=(_,e)=>{
            var g=e.Graphics;
            int y=altMarka.Height;
            if(y<110)return;
            using var ev=new SolidBrush(Color.FromArgb(66,66,136));
            using var cam=new SolidBrush(Color.FromArgb(177,172,255));
            for(int i=0;i<9;i++){
                int x=i*52,h=Math.Min(y-68,44+i*29%83);
                g.FillRectangle(ev,x,y-h,48,h);
                for(int j=0;j<3;j++)for(int k=0;k<(h-8)/15;k++)
                    if((i+j+k)%3!=0)g.FillRectangle(cam,x+6+j*14,y-h+8+k*15,8,8);
            }
        };
        altMarka.Resize+=(_,_)=>altMarka.Invalidate();
        markaPaneli.Controls.Add(altMarka,0,3);
        ana.Controls.Add(markaPaneli, 0, 0);

        var sag = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
            Margin = new Padding(0), Padding = new Padding(18)
        };
        sag.RowStyles.Add(new RowStyle(SizeType.Absolute, 45));
        sag.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var tema = YurtTema.TemaButonu();
        tema.Size = new Size(140, 38);
        tema.Anchor = AnchorStyles.Right;
        sag.Controls.Add(tema, 0, 0);

        var form = new TableLayoutPanel
        {
            Tag = YurtTema.Kart, Width = 448, Height = 430,
            ColumnCount = 1, RowCount = 10, Anchor = AnchorStyles.None,
            Padding = new Padding(24, 15, 24, 15)
        };
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        int[] yukseklikler = { 54, 33, 29, 46, 29, 46, 37, 53, 47, 18 };
        foreach (var h in yukseklikler) form.RowStyles.Add(new RowStyle(SizeType.Absolute, h));
        var baslik=YurtTema.Baslik("Öğrenci girişi",21);
        var yonerge=YurtTema.Baslik("",10,true);
        var alanAdi=Etiket("Öğrenci numarası",10,true);
        form.Controls.Add(baslik,0,0);form.Controls.Add(yonerge,0,1);form.Controls.Add(alanAdi,0,2);
        txtKullanici.Dock = DockStyle.Fill;
        txtKullanici.Properties.AutoHeight = false;
        form.Controls.Add(txtKullanici, 0, 3);
        form.Controls.Add(Etiket("Şifre", 10, true), 0, 4);
        txtSifre.Dock = DockStyle.Fill;
        txtSifre.Properties.AutoHeight = false;
        txtSifre.Properties.UseSystemPasswordChar = true;
        form.Controls.Add(txtSifre, 0, 5);

        var sifreGoster = new CheckBox { Text = "Şifreyi göster", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10) };
        sifreGoster.CheckedChanged += (_, _) => txtSifre.Properties.UseSystemPasswordChar = !sifreGoster.Checked;
        var sec=new FlowLayoutPanel{Dock=DockStyle.Fill,Margin=Padding.Empty};
        sifreGoster.AutoSize=true;sec.Controls.Add(sifreGoster);
        var hatirla=new System.Windows.Forms.CheckBox{AutoSize=true,Text="Adımı hatırla",Font=new Font("Segoe UI",10)};
        sec.Controls.Add(hatirla);
        form.Controls.Add(sec,0,6);
        var klasor=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"YurtDestek");
        string Yol()=>System.IO.Path.Combine(klasor,"son-ad-"+_rol+".txt");
        FormClosed+=(_,_)=>{
            if(Oturum==null)return;
            try{
                if(!hatirla.Checked)System.IO.File.Delete(Yol());
                else{System.IO.Directory.CreateDirectory(klasor);System.IO.File.WriteAllText(Yol(),txtKullanici.Text.Trim());}
                System.IO.File.Delete(System.IO.Path.Combine(klasor,"son-ad.txt"));
            }catch(System.IO.IOException){}catch(UnauthorizedAccessException){}
        };
        txtSifre.Properties.NullValuePrompt="Şifrenizi girin";
        btnGiris.Text = "Giriş yap";
        btnGiris.Tag = YurtTema.AnaButon;
        btnGiris.Dock = DockStyle.Fill;
        btnGiris.Click += async (_, _) => await GirisAsync();
        form.Controls.Add(btnGiris, 0, 7);

        var linkler = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true };
        var etkinlestir = new System.Windows.Forms.LinkLabel { Text = "Hesabımı etkinleştir", AutoSize = true, Font = new Font("Segoe UI", 10), Margin = new Padding(3, 10, 14, 0) };
        etkinlestir.LinkClicked += (_, _) =>
        {
            using var pencere = new HesapKurtarmaFormu(true, txtKullanici.Text.Trim());
            pencere.ShowDialog(this);
        };
        var sifremiUnuttum = new System.Windows.Forms.LinkLabel { Text = "Şifremi unuttum", AutoSize = true, Font = new Font("Segoe UI", 10), Margin = new Padding(3, 10, 3, 0) };
        sifremiUnuttum.LinkClicked += (_, _) =>
        {
            using var pencere = new HesapKurtarmaFormu(false, txtKullanici.Text.Trim());
            pencere.ShowDialog(this);
        };
        linkler.Controls.Add(etkinlestir);
        linkler.Controls.Add(sifremiUnuttum);
        form.Controls.Add(linkler, 0, 8);
        sag.Controls.Add(form, 0, 1);
        ana.Controls.Add(sag, 1, 0);
        var ipucu7=YurtModern.Metin("",10,false,true);
        linkler.Controls.Add(ipucu7);ipucu7.AutoSize=false;ipucu7.Size=new Size(382,32);ipucu7.Dock=DockStyle.None;ipucu7.Margin=new Padding(2,10,0,0);
        var adlar=new[]{"Öğrenci","Personel","Yönetici"};
        void Sec(int i){
            if(!btnGiris.Enabled)return;
            _rol=GirisTuru7.Kod(i);
            _giris=adlar[i]+" girişi";
            baslik.Text=_giris;Text="YurtDestek  |  "+_giris;
            yonerge.Text=new[]{"Arızalarını bildir ve takip et.","Teknik görevlerini görüntüle ve güncelle.","Yurt kayıtlarını ve arızaları yönet."}[i];
            alanAdi.Text=new[]{"Öğrenci numarası","Personel kullanıcı adı","Yönetici kullanıcı adı"}[i];
            txtKullanici.AccessibleName=alanAdi.Text;
            txtKullanici.Properties.NullValuePrompt=i==0?"Öğrenci numaranızı girin":"Kullanıcı adınızı girin";
            btnGiris.Text=adlar[i]+" olarak giriş yap";
            etkinlestir.Visible=sifremiUnuttum.Visible=i==0;ipucu7.Visible=i!=0;
            
            ipucu7.Text=i==1?"Giriş bilgileri için yurt yönetimine başvurun.":"Yalnızca yetkili yönetici hesapları giriş yapabilir.";
            txtSifre.Text="";sifreGoster.Checked=false;txtKullanici.Text="";hatirla.Checked=false;
            try{if(System.IO.File.Exists(Yol())){txtKullanici.Text=System.IO.File.ReadAllText(Yol());hatirla.Checked=true;}}
            catch(System.IO.IOException){}catch(UnauthorizedAccessException){}
            for(int j=0;j<3;j++){
                var b=roller.Controls[j];b.Tag=i==j?YurtTema.AnaButon:YurtTema.YanButon;
                b.AccessibleName=adlar[j]+(i==j?" seçili":"");b.Invalidate();
            }
            if(IsHandleCreated){YurtTema.Uygula(this);txtKullanici.Focus();}
        }
        for(int j=0;j<3;j++){
            int i=j;roller.Controls.Add(YurtModern.Buton(adlar[i],()=>{if(_rol!=GirisTuru7.Kod(i))Sec(i);},false,102));
        }
        void Sigdir(){foreach(Control b in roller.Controls)b.Width=Math.Max(80,roller.ClientSize.Width/3-7);}
        roller.Resize+=(_,_)=>Sigdir();Sigdir();Sec(0);
        AcceptButton = btnGiris;
    }

    private static Label Etiket(
        string metin, float boyut, bool kalin = false)
    {
        return new Label
        {
            Text = metin,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.FromArgb(20, 46, 70),
            Font = new Font("Segoe UI", boyut,
                kalin ? FontStyle.Bold : FontStyle.Regular)
        };
    }

    private async Task GirisAsync()
    {
        if (string.IsNullOrWhiteSpace(txtKullanici.Text) ||
            string.IsNullOrWhiteSpace(txtSifre.Text))
        {
            XtraMessageBox.Show(
                "Lütfen kullanıcı adınızı ve şifrenizi girin.");

            return;
        }

        if(!btnGiris.Enabled)return;
        _roller.Enabled=txtKullanici.Enabled=txtSifre.Enabled=false;
        btnGiris.Enabled = false;
        btnGiris.Text = "Giriş yapılıyor...";

        try
        {
            var sonuc = await ApiClient.GirisYapAsync(
                txtKullanici.Text.Trim(),
                txtSifre.Text);

            if (sonuc == null || !sonuc.Basarili)
            {
                XtraMessageBox.Show(
                    "Kullanıcı adı veya şifre hatalı.");

                return;
            }

            if (string.IsNullOrWhiteSpace(sonuc.Token) ||
                sonuc.Rol is not ("Ogrenci" or "Yonetici" or "Personel"))
            {
                XtraMessageBox.Show("Geçersiz oturum bilgisi.");
                return;
            }

            if(!GirisTuru7.Uygun(_rol,sonuc.Rol)){
                XtraMessageBox.Show("Bu hesap seçtiğiniz giriş türüne ait değil. Uygun rolü seçip tekrar deneyin.",_giris);
                return;
            }
            Oturum = sonuc;
            DialogResult = DialogResult.OK;
        }
        catch (HttpRequestException)
        {
            XtraMessageBox.Show(
                "Sunucuya bağlanılamadı. API'nin açık olduğunu kontrol edin.");
        }
        catch (TaskCanceledException)
        {
            XtraMessageBox.Show("Bağlantı zaman aşımına uğradı.");
        }
        catch (InvalidOperationException ex)
        {
            XtraMessageBox.Show(ex.Message);
        }
        finally
        {
            txtSifre.Text = "";
            _roller.Enabled=txtKullanici.Enabled=txtSifre.Enabled=true;
            btnGiris.Enabled = true;
            btnGiris.Text = _giris.Split(' ')[0]+" olarak giriş yap";
        }
    }
}
