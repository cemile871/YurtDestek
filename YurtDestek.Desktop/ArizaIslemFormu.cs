using DevExpress.XtraEditors;
using System.Drawing;
using System.Windows.Forms;
using YurtDestek.Core.Enums;

namespace YurtDestek.Desktop;

public class ArizaIslemFormu : YurtFormu
{
    private readonly OturumBilgisi _oturum;
    private readonly ArizaApiKaydi _ariza;

    private readonly TextEdit _baslik = new();
    private readonly MemoEdit _aciklama = new();

    private readonly System.Windows.Forms.ComboBox
        _kategori = new();

    private readonly System.Windows.Forms.ComboBox
        _oncelik = new();

    private int _puan;

    private readonly MemoEdit _yorum = new();

    private readonly FlowLayoutPanel _butonlar = new();

    private readonly TableLayoutPanel _govde = new();

    public ArizaIslemFormu(
        OturumBilgisi oturum,
        ArizaApiKaydi ariza)
    {
        _oturum = oturum;
        _ariza = ariza;

        Text = "YurtDestek | Arıza işlemleri";
        ClientSize = new Size(720, 650);
        MinimumSize = new Size(580, 500);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.White;

        _govde.Dock = DockStyle.Fill;
        _govde.ColumnCount = 1;
        _govde.AutoScroll = true;
        _govde.Padding = new Padding(25);

        Controls.Add(_govde);

        SatirEkle(UstBaslik(
            $"#{ariza.Id} - {ariza.Baslik}", 22), 55);

        SatirEkle(UstBaslik(
            $"Mevcut durum: {YurtTema.DurumMetni(ariza.Durum)}", 11), 35);

        if (ariza.Durum == ArizaDurumu.Bildirildi)
        {
            DuzenlemeEkraniHazirla();
        }
        else if (ariza.Durum == ArizaDurumu.Cozuldu)
        {
            Text="YurtDestek | Çözümü değerlendir";
            DegerlendirmeEkraniHazirla();
        }
        else
        {
            SatirEkle(UstBaslik(
                "Bu durumdaki arızaya işlem yapılamaz.", 12), 70);
        }

        _butonlar.Dock = DockStyle.Fill;
        _butonlar.FlowDirection = FlowDirection.RightToLeft;

        var kapat = new YdButon
        {
            Text = "Kapat",
            Size = new Size(94, ariza.Durum==ArizaDurumu.Cozuldu?50:40)
        };

        _butonlar.WrapContents=false;_butonlar.AutoScroll=true;
        kapat.Click += (_, _) => Close();

        _butonlar.Controls.Add(kapat);
        SatirEkle(_butonlar, 60);
    }

    private static Label UstBaslik(string metin, int boyut)
    {
        return new Label
        {
            Text = metin,
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", boyut, FontStyle.Bold),
            ForeColor = Color.FromArgb(20, 46, 70)
        };
    }

    private void SatirEkle(Control kontrol, int yukseklik)
    {
        int satir = _govde.RowCount++;

        _govde.RowStyles.Add(
            new RowStyle(SizeType.Absolute, yukseklik));

        kontrol.Dock = DockStyle.Fill;
        _govde.Controls.Add(kontrol, 0, satir);
    }

    private void ButonEkle(string metin, Func<Task> islem)
    {
        var buton = new YdButon
        {
            Text = metin=="Çözümü onayla"?"✓  Çözümü onayla":metin,
            Tag = metin=="Çözümü onayla"?YurtTema.AnaButon:null,
            Size = _ariza.Durum==ArizaDurumu.Cozuldu?new Size(metin=="Çözümü onayla"?218:155,50):new Size(200, 40)
        };

        buton.Click += async (_, _) =>
        {
            _govde.Enabled = false;

            try
            {
                await islem();
            }
            catch (InvalidOperationException ex)
            {
                XtraMessageBox.Show(ex.Message);
            }
            catch
            {
                XtraMessageBox.Show(
                    "İşlem gerçekleştirilemedi. Bağlantınızı kontrol edin.");
            }
            finally
            {
                if (!IsDisposed)
                    _govde.Enabled = true;
            }
        };

        _butonlar.Controls.Add(buton);
    }

    private void DuzenlemeEkraniHazirla()
    {
        SatirEkle(UstBaslik("Başlık", 11), 28);

        _baslik.Text = _ariza.Baslik;
        _baslik.Properties.AutoHeight = false;
        _baslik.Properties.MaxLength = 200;

        SatirEkle(_baslik, 42);

        SatirEkle(UstBaslik("Açıklama", 11), 28);

        _aciklama.Text = _ariza.Aciklama;
        _aciklama.Properties.MaxLength = 4000;

        SatirEkle(_aciklama, 125);

        SatirEkle(UstBaslik("Kategori", 11), 28);

        _kategori.DropDownStyle = ComboBoxStyle.DropDownList;
        SatirEkle(_kategori, 40);

        SatirEkle(UstBaslik("Öncelik", 11), 28);

        _oncelik.DropDownStyle = ComboBoxStyle.DropDownList;

        _oncelik.Items.AddRange(
            new object[] { "Düşük", "Normal", "Yüksek", "Acil" });

        _oncelik.SelectedIndex = (int)_ariza.Oncelik - 1;

        SatirEkle(_oncelik, 40);

        ButonEkle("Değişiklikleri kaydet", GuncelleAsync);
        ButonEkle("Arızayı sil", SilAsync);

        Shown += async (_, _) =>
        {
            _govde.Enabled = false;

            try
            {
                _kategori.DisplayMember = "Ad";
                _kategori.ValueMember = "Id";

                _kategori.DataSource =
                    await ArizaBildirimApiClient
                        .KategorilerAsync(_oturum);

                _kategori.SelectedValue = _ariza.KategoriId;
            }
            catch
            {
                XtraMessageBox.Show("Kategoriler yüklenemedi.");
            }
            finally
            {
                _govde.Enabled = true;
            }
        };
    }

    private void DegerlendirmeEkraniHazirla()
    {
        var kart=YurtModern.Kart(3,42,108,44);
        kart.Padding=new Padding(14,10,14,10);
        kart.Margin=new Padding(3,8,3,6);
        kart.Controls.Add(YurtModern.Metin("Çözümden ne kadar memnun kaldınız?",15,true),0,0);
        var satir=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=5,RowCount=1,Margin=Padding.Empty};
        satir.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        var sonuc=YurtModern.Metin("Puan vermek için bir yıldız seçin.",11,true);
        sonuc.Tag="ipucu";sonuc.Padding=new Padding(12,0,0,0);
        var yildizlar=new Yildiz[5];
        void Sec(int n){
            _puan=n;
            for(int j=0;j<5;j++){
                var b=yildizlar[j];
                b.Dolu=j<n;b.Secili=j+1==n;
                b.AccessibleName=b.Text+(b.Secili?" seçildi":"");
                b.Invalidate();
            }
            sonuc.Text=$"Puanınız   {n} / 5    ·    {Yildiz.Ad(n)}";
        }
        for(int i=0;i<5;i++){
            int n=i+1;
            satir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,20));
            var b=yildizlar[i]=new Yildiz(n);
            b.Click+=(_,_)=>Sec(n);
            b.PreviewKeyDown+=(_,e)=>{if(e.KeyCode is Keys.Left or Keys.Right)e.IsInputKey=true;};
            b.KeyDown+=(_,e)=>{
                if(e.KeyCode is Keys.Left or Keys.Right){
                    int hedef=Math.Clamp(n+(e.KeyCode==Keys.Right?1:-1),1,5);
                    yildizlar[hedef-1].Focus();Sec(hedef);e.SuppressKeyPress=true;
                }
            };
            satir.Controls.Add(b,i,0);
        }
        kart.Controls.Add(satir,0,1);kart.Controls.Add(sonuc,0,2);
        SatirEkle(kart,234);
        SatirEkle(YurtModern.Metin("Yorumunuz veya tekrar açma gerekçeniz",12,true),42);
        _yorum.Properties.MaxLength=2000;
        _yorum.Properties.NullValuePrompt="Onaylarken yorum isteğe bağlı. Tekrar açmak için en az 5 karakter yazın.";
        _yorum.Properties.BorderStyle=DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        var alan=new Panel{Tag=YurtTema.Kart,Padding=new Padding(12,9,12,9)};
        _yorum.Dock=DockStyle.Fill;alan.Controls.Add(_yorum);
        SatirEkle(alan,136);
        SatirEkle(YurtModern.Metin("Sorun devam ediyorsa puan vermeden tekrar açabilirsiniz.",10,false,true),32);
        ButonEkle("Çözümü onayla", OnaylaAsync);
        ButonEkle("Tekrar aç", TekrarAcAsync);
    }

    private sealed class Yildiz : System.Windows.Forms.Button
    {
        internal bool Dolu,Secili;
        private bool _ust;
        internal static string Ad(int n)=>n switch{1=>"Çok kötü",2=>"Kötü",3=>"Orta",4=>"İyi",5=>"Çok iyi",_=>""};
        internal Yildiz(int n){
            Text=$"{n} · {Ad(n)}";AccessibleName=Text;Cursor=Cursors.Hand;
            Dock=DockStyle.Fill;Margin=new Padding(4,5,4,5);DoubleBuffered=true;ResizeRedraw=true;
            MouseEnter+=(_,_)=>{_ust=true;Invalidate();};
            MouseLeave+=(_,_)=>{_ust=false;Invalidate();};
            GotFocus+=(_,_)=>Invalidate();LostFocus+=(_,_)=>Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e){
            int w=Width,h=Height;if(w<34||h<40)return;
            var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(YurtTema.Yuzey);
            var renk=Secili?YurtTema.Vurgu:(_ust||Focused)?YdCiz.Ton:YurtTema.Koyu?Color.FromArgb(44,44,75):Color.FromArgb(248,246,255);
            var r=new Rectangle(1,1,w-3,h-3);
            YdCiz.Kutu(g,r,15,renk,_ust||Focused?YurtTema.VurguAcik:YurtTema.Cizgi);
            float cap=Math.Min(23,Math.Min(w/3f,(h-34)/2f)),cy=(h-25)/2f;
            var pts=new PointF[10];
            for(int j=0;j<10;j++){
                double a=j*Math.PI/5-Math.PI/2;
                float t=j%2==0?cap:cap*.49f;
                pts[j]=new PointF(w/2f+(float)Math.Cos(a)*t,cy+(float)Math.Sin(a)*t);
            }
            using var dolgu=new SolidBrush(Dolu?Color.FromArgb(255,200,54):YurtTema.Yuzey);
            using var cizgi=new Pen(Dolu?(Secili?Color.FromArgb(255,225,120):Color.FromArgb(193,118,5)):YurtTema.VurguAcik,2.2f){LineJoin=System.Drawing.Drawing2D.LineJoin.Round};
            g.FillPolygon(dolgu,pts);g.DrawPolygon(cizgi,pts);
            YdCiz.Yazi(g,Text,new Rectangle(0,h-34,w,28),w<110?9:10,Secili?Color.White:YurtTema.Metin,true,true);
            if(Focused&&ShowFocusCues){
                using var odak=YdCiz.Yol(Rectangle.Inflate(r,-4,-4),11);
                using var kalem=new Pen(Secili?Color.White:YurtTema.VurguAcik){DashStyle=System.Drawing.Drawing2D.DashStyle.Dot};
                g.DrawPath(kalem,odak);
            }
        }
    }

    private async Task GuncelleAsync()
    {
        if (string.IsNullOrWhiteSpace(_baslik.Text) ||
            string.IsNullOrWhiteSpace(_aciklama.Text))
        {
            XtraMessageBox.Show(
                "Başlık ve açıklama boş bırakılamaz.");

            return;
        }

        if (_kategori.SelectedItem is not KategoriSecenek kategori)
        {
            XtraMessageBox.Show("Kategori seçin.");
            return;
        }

        await ArizaIslemApiClient.GuncelleAsync(
            _oturum,
            _ariza.Id,
            _baslik.Text.Trim(),
            _aciklama.Text.Trim(),
            kategori.Id,
            _oncelik.SelectedIndex + 1);

        XtraMessageBox.Show("Arıza güncellendi.");

        DialogResult = DialogResult.OK;
    }

    private async Task SilAsync()
    {
        var cevap = XtraMessageBox.Show(
            "Bu arıza bildirimini silmek istediğinize emin misiniz?",
            "Arıza sil",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (cevap != DialogResult.Yes)
            return;

        await ArizaIslemApiClient.SilAsync(
            _oturum, _ariza.Id);

        XtraMessageBox.Show("Arıza silindi.");

        DialogResult = DialogResult.OK;
    }

    private async Task OnaylaAsync()
    {
        if (_puan is < 1 or > 5){
            XtraMessageBox.Show("Lütfen çözümü onaylamadan önce bir yıldız seçin.","Çözüm puanı");
            return;
        }
        var cevap = XtraMessageBox.Show(
            $"Çözümü {_puan}/5 puanla onaylıyor musunuz?",
            "Çözümü onayla",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (cevap != DialogResult.Yes)
            return;

        await ArizaIslemApiClient.OnaylaAsync(
            _oturum,
            _ariza.Id,
            _puan,
            _yorum.Text.Trim());

        XtraMessageBox.Show(
            "Çözüm onaylandı. Teşekkür ederiz.");

        DialogResult = DialogResult.OK;
    }

    private async Task TekrarAcAsync()
    {
        string gerekce = _yorum.Text.Trim();

        if (gerekce.Length < 5)
        {
            XtraMessageBox.Show(
                "Arızanın neden çözülmediğini açıklayın.");

            return;
        }

        await ArizaIslemApiClient.TekrarAcAsync(
            _oturum, _ariza.Id, gerekce);

        XtraMessageBox.Show(
            "Arıza tekrar açıldı.");

        DialogResult = DialogResult.OK;
    }
}
