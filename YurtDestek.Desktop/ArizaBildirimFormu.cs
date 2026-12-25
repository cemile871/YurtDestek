using DevExpress.XtraEditors;
using System.Drawing;
using System.Windows.Forms;
using System.IO;

namespace YurtDestek.Desktop;

public class ArizaBildirimFormu : YurtFormu
{
    private readonly OturumBilgisi _oturum;
    internal event Action<object?, bool>? SayfaTamamlandi;
    private bool _kaydediliyor, _kategoriElle, _oncelikElle;
    private CancellationTokenSource? _oneriIstek;

    private readonly TextEdit _baslik = new();
    private readonly MemoEdit _aciklama = new();
    private readonly System.Windows.Forms.ComboBox _kategori = new();
    private readonly System.Windows.Forms.ComboBox _oncelik = new();
    private readonly SimpleButton _oneri = new YdButon();
    private readonly SimpleButton _kaydet = new YdButon();
    private readonly Label _sonuc = new();
    private readonly List<string> _fotografYollari = new();
    
    private readonly FlowLayoutPanel _fotografAlan = new() { Dock = DockStyle.Fill, WrapContents = false, AutoScroll = true };
    private readonly Label _fotoSayac = new();
    private readonly System.Windows.Forms.ProgressBar _ilerleme = new() { Dock = DockStyle.Fill, Visible = false };
    private const int FotografSiniri = 3;

    private readonly List<SecimKarti> _karolar=new();
    private readonly List<KategoriSecenek> _hizli=new();
    private readonly ContextMenuStrip _diger=new();
    private readonly ToolTip _ipucu=new();
    private readonly TableLayoutPanel _kategoriler=new(){ColumnCount=5,RowCount=1,Dock=DockStyle.Fill,Margin=Padding.Empty};
    private void KaroDurumu(){
        var sec=_kategori.SelectedItem as KategoriSecenek;
        for(int i=0;i<_karolar.Count;i++){
            var k=_karolar[i];
            bool son=i==_karolar.Count-1;
            k.Secili=sec!=null && (son?!_hizli.Contains(sec):_hizli[i]==sec);
            if(son)k.Text=k.Secili?sec!.Ad+" ▾":"Diğer  ▾";
            k.AccessibleName=k.Text+(k.Secili?" seçildi":"");k.Invalidate();
        }
    }
    void KaroKur(List<KategoriSecenek> liste){
        var tipler=new[]{("Su Tesisati","Su tesisatı","su"),("Elektrik","Elektrik","elektrik"),("Isitma","Isıtma","isitma"),("Internet","İnternet","internet")};
        void Sec(KategoriSecenek k){if(_kaydediliyor)return;_kategoriElle=true;_kategori.SelectedItem=k;KaroDurumu();}
        foreach(var (ad,etiket,ikon) in tipler){
            var kayit=liste.FirstOrDefault(x=>x.Ad==ad||string.Equals(x.Ad,etiket,StringComparison.CurrentCultureIgnoreCase));
            if(kayit==null)continue;
            _hizli.Add(kayit);
            _karolar.Add(new SecimKarti(etiket,ikon,()=>Sec(kayit)));
        }
        foreach(var diger in liste.Except(_hizli)){
            var ad=diger.Ad switch{"Kapi ve Pencere"=>"Kapı ve pencere","Aydinlatma"=>"Aydınlatma","Diger"=>"Diğer",_=>diger.Ad};
            _diger.Items.Add(ad,null,(_,_)=>Sec(diger));
        }
        var menu=new SecimKarti("Diğer  ▾","diger",()=>{if(!_kaydediliyor)_diger.Show(_karolar.Last(),new Point(0,_karolar.Last().Height));});
        menu.Enabled=_diger.Items.Count>0;_karolar.Add(menu);
        _kategoriler.RowStyles.Add(new RowStyle(SizeType.Percent,100));_kategoriler.ColumnCount=_karolar.Count;
        for(int i=0;i<_karolar.Count;i++){
            _kategoriler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100f/_karolar.Count));
            _kategoriler.Controls.Add(_karolar[i],i,0);
        }
        _kategori.SelectedIndexChanged+=(_,_)=>KaroDurumu();KaroDurumu();
    }

    public ArizaBildirimFormu(OturumBilgisi oturum)
    {
        _oturum=oturum;Text="YurtDestek | Arıza bildirimi oluştur";
        ClientSize=new Size(1150,780);StartPosition=FormStartPosition.CenterParent;
        var dis=new Panel{Dock=DockStyle.Fill,AutoScroll=true};
        var kok=new TableLayoutPanel{ColumnCount=2,RowCount=2,Padding=new Padding(14),Margin=Padding.Empty};
        kok.RowStyles.Add(new RowStyle(SizeType.Absolute,130));kok.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        kok.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));kok.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,285));
        var ust=YdCiz.Baslik("Arıza Bildirimi Oluştur","Odanda bir sorun mu var? Bildir, ilgilenelim.");
        kok.Controls.Add(ust,0,0);kok.SetColumnSpan(ust,2);
        var form=YurtModern.Kart(10);form.Padding=new Padding(17,10,17,10);form.Margin=new Padding(0,9,0,0);
        form.RowStyles.Clear();
        int[] olcu={36,90,36,48,36,-100,42,110,10,58};
        foreach(int h in olcu)form.RowStyles.Add(new RowStyle(h<0?SizeType.Percent:SizeType.Absolute,Math.Abs(h)));
        kok.Controls.Add(form,0,1);
        Control Adim(int n,string metin){
            var c=YdCiz.Alan((g,w,h)=>{
                g.Clear(YurtTema.Yuzey);int d=Math.Min(30,h-3);
                if(d<3)return;
                using var b=new SolidBrush(YurtTema.Vurgu);g.FillEllipse(b,3,(h-d)/2,d,d);
                YdCiz.Yazi(g,n.ToString(),new Rectangle(3,(h-d)/2,d,d),10,Color.White,true,true);
                YdCiz.Yazi(g,metin,new Rectangle(12+d,0,w-d-12,h),w<390?10:12,YurtTema.Metin,true);
            });c.AccessibleName=metin;return c;
        }
        TableLayoutPanel Iki(int en){
            var p=new TableLayoutPanel{ColumnCount=2,RowCount=1,Dock=DockStyle.Fill,Margin=Padding.Empty};
            p.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));p.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,en));return p;
        }
        var bas=Iki(220);bas.Controls.Add(Adim(1,"Arıza kategorisi"),0,0);
        var oda=YurtModern.Metin("Kayıtlı odam",10,true);oda.Tag="ipucu";oda.Padding=new Padding(10,0,0,0);
        bas.Controls.Add(oda,1,0);form.Controls.Add(bas,0,0);
        Shown+=async(_,_)=>{
            try{var v=await YurtVeriApi.Getir<ProfilVerisi>(_oturum,"api/hesap/ben");
                if(!IsDisposed)oda.Text=$"Kayıtlı oda    {v.Blok}-{v.OdaNumarasi}";}catch{}
        };
        form.Controls.Add(_kategoriler,0,1);
        form.Controls.Add(Adim(2,"Arıza başlığı  *"),0,2);
        _baslik.Dock=DockStyle.Fill;_baslik.Properties.AutoHeight=false;_baslik.Properties.MaxLength=200;
        _baslik.Properties.NullValuePrompt="Örn. Kalorifer ısınmıyor";
        _aciklama.Dock=DockStyle.Fill;_aciklama.Properties.MaxLength=4000;
        _aciklama.Properties.NullValuePrompt="Sorunun nerede ve ne zaman başladığını anlat…";
        Control Alan(TextEdit edit){
            var p=new Panel{Dock=DockStyle.Fill,Tag=YurtTema.Kart,Padding=new Padding(11,4,11,4)};
            edit.Properties.BorderStyle=DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
            p.Controls.Add(edit);return p;
        }
        form.Controls.Add(Alan(_baslik),0,3);
        var ac=Iki(128);ac.Controls.Add(Adim(3,"Arıza açıklaması  *"),0,0);
        var say=YurtModern.Metin("0 / 4000",10,false,true);
        _aciklama.EditValueChanged+=(_,_)=>say.Text=$"{_aciklama.Text.Length} / 4000";
        ac.Controls.Add(say,1,0);form.Controls.Add(ac,0,4);form.Controls.Add(Alan(_aciklama),0,5);
        TableLayoutPanel Bol(){
            var p=new TableLayoutPanel{ColumnCount=2,RowCount=1,Dock=DockStyle.Fill,Margin=Padding.Empty};
            p.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            foreach(int n in new[]{46,54})p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,n));return p;
        }
        var alt=Bol();var etiket=Bol();var foto=Iki(76);
        foto.Controls.Add(Adim(4,"Fotoğraf ekle"),0,0);_fotoSayac.Dock=DockStyle.Fill;foto.Controls.Add(_fotoSayac,1,0);
        etiket.Controls.Add(foto,0,0);etiket.Controls.Add(Adim(5,"Öncelik seviyesi"),1,0);form.Controls.Add(etiket,0,6);
        alt.Controls.Add(_fotografAlan,0,0);
        _fotografAlan.AllowDrop=true;
        _fotografAlan.DragEnter+=(_,e)=>e.Effect=!_kaydediliyor&&e.Data?.GetDataPresent(DataFormats.FileDrop)==true?DragDropEffects.Copy:DragDropEffects.None;
        _fotografAlan.DragDrop+=(_,e)=>{if(!_kaydediliyor&&e.Data?.GetData(DataFormats.FileDrop) is string[] yollar)FotograflariEkle(yollar);};
        _fotografAlan.AutoScroll=false;_fotografAlan.SizeChanged+=(_,_)=>FotoBoyut();
        _oncelik.Items.AddRange(new object[]{"Düşük","Normal","Yüksek","Acil"});_oncelik.SelectedIndex=1;
        var secimler=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=4,RowCount=1,Margin=Padding.Empty};
        secimler.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        for(int i=0;i<4;i++){
            int n=i;secimler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,25));
            var b=new SecimKarti(_oncelik.Items[n]!.ToString()!,"",()=>{if(!_kaydediliyor){_oncelikElle=true;_oncelik.SelectedIndex=n;}}){Seviye=n};
            secimler.Controls.Add(b,n,0);
        }
        void Renkle(){foreach(SecimKarti b in secimler.Controls){b.Secili=b.Seviye==_oncelik.SelectedIndex;b.AccessibleName=b.Text+(b.Secili?" seçildi":"");b.Invalidate();}}
        _oncelik.SelectedIndexChanged+=(_,_)=>Renkle();Renkle();
        alt.Controls.Add(secimler,1,0);form.Controls.Add(alt,0,7);form.Controls.Add(_ilerleme,0,8);
        var tus=Iki(127);_kaydet.Text="Arıza Bildirimini Gönder   →";_kaydet.Tag=YurtTema.AnaButon;
        _kaydet.Dock=DockStyle.Fill;_kaydet.Enabled=false;_kaydet.Click+=async(_,_)=>await KaydetAsync();
        tus.Controls.Add(_kaydet,0,0);
        var vaz=YurtModern.Buton("Vazgeç",()=>{
            if(_kaydediliyor)return;_oneriIstek?.Cancel();
            if(TopLevel)DialogResult=DialogResult.Cancel;else{Temizle();SayfaTamamlandi?.Invoke(this,false);}
        });vaz.Dock=DockStyle.Fill;tus.Controls.Add(vaz,1,0);form.Controls.Add(tus,0,9);
        var bilgi=YurtModern.Kart(6,48,108,82,54,136);bilgi.Tag="bilgi5";bilgi.Margin=new Padding(12,9,0,0);bilgi.Padding=new Padding(13);
        bilgi.Controls.Add(YurtModern.Metin("✦   Bilgiler",15,true),0,0);
        bilgi.Controls.Add(YurtModern.Metin("✓  Bildirimini gönderdikten sonra Arızalarım sayfasından takip edebilirsin.",10),0,1);
        bilgi.Controls.Add(YurtModern.Metin("✓  Fotoğraf isteğe bağlı. En fazla üç JPG veya PNG dosyası ekleyebilirsin.",10),0,2);
        _oneri.Text="Öneri iste";_oneri.Tag=YurtTema.AnaButon;_oneri.Dock=DockStyle.Fill;_oneri.Enabled=false;
        _oneri.Click+=async(_,_)=>await OneriAlAsync(false);bilgi.Controls.Add(_oneri,0,3);
        _sonuc.Tag="ipucu";_sonuc.Padding=new Padding(6);_sonuc.Dock=DockStyle.Fill;_sonuc.AutoEllipsis=true;
        _sonuc.Text="Başlık ve açıklama yazıldığında öneri hazırlanır.";_sonuc.TextChanged+=(_,_)=>_ipucu.SetToolTip(_sonuc,_sonuc.Text);
        bilgi.Controls.Add(_sonuc,0,4);
        var alet=YdCiz.Alan((g,w,h)=>{g.Clear(YdCiz.Ton);int d=Math.Min(w,h);g.DrawImage(YdCiz.Resim("alet"),(w-d)/2,(h-d)/2,d,d);});
        YdCiz.Yuvarla(alet,20);bilgi.Controls.Add(alet,0,5);kok.Controls.Add(bilgi,1,1);
        dis.Controls.Add(kok);Controls.Add(dis);
        void Yerles(){
            int w=Math.Max(750,dis.ClientSize.Width),h=Math.Clamp(dis.ClientSize.Height,670,1100);
            bool dar=w<1010;
            kok.SuspendLayout();
            kok.Size=new Size(w,h);kok.Padding=new Padding(h<780?8:16);
            kok.RowStyles[0].Height=Math.Clamp(h/7,88,154);
            int adim=Math.Clamp((h-670)/20+36,36,56);
            foreach(int n in new[]{0,2,4,6})form.RowStyles[n].Height=adim;
            form.RowStyles[1].Height=Math.Clamp(h/8,82,132);
            form.RowStyles[3].Height=Math.Clamp(h/17,48,62);
            form.RowStyles[7].Height=Math.Clamp(h/7,98,154);
            form.RowStyles[9].Height=Math.Clamp(h/16,54,70);
            kok.Top=Math.Max(0,(dis.ClientSize.Height-h)/2);
            kok.ColumnStyles[1].Width=dar?0:Math.Clamp(w/5,226,330);
            if(_oneri.Parent==bilgi && dar){
                bilgi.Controls.Remove(_oneri);bilgi.Controls.Remove(_sonuc);
                _sonuc.Padding=new Padding(2);bas.Controls.Remove(oda);bas.Controls.Add(_oneri,1,0);
                ac.Controls.Remove(say);ac.Controls.Add(_sonuc,1,0);ac.ColumnStyles[1].Width=305;
            }else if(!dar && _oneri.Parent==bas){
                _sonuc.Padding=new Padding(6);bas.Controls.Remove(_oneri);ac.Controls.Remove(_sonuc);bas.Controls.Add(oda,1,0);ac.Controls.Add(say,1,0);
                ac.ColumnStyles[1].Width=128;bilgi.Controls.Add(_oneri,0,3);bilgi.Controls.Add(_sonuc,0,4);
            }
            bilgi.Visible=!dar;
            kok.ResumeLayout(true);
        }
        dis.SizeChanged+=(_,_)=>Yerles();Yerles();FotograflariGoster();
        Disposed+=(_,_)=>{_kategori.Dispose();_oncelik.Dispose();_diger.Dispose();_ipucu.Dispose();oda.Dispose();say.Dispose();};
        _kategori.SelectionChangeCommitted += (_, _) => _kategoriElle = true;
        _oncelik.SelectionChangeCommitted += (_, _) => _oncelikElle = true;
        _baslik.EditValueChanged += (_, _) => { if(!_kaydediliyor) _ = OneriAlAsync(true); };
        _aciklama.EditValueChanged += (_, _) => { if(!_kaydediliyor) _ = OneriAlAsync(true); };
        Disposed += (_, _) => _oneriIstek?.Cancel();
        Shown += async (_, _) => await KategorileriYukleAsync();
    }

    private static Label Etiket(string metin, int boyut = 11)
    {
        return new Label
        {
            Text = metin,
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", boyut, FontStyle.Bold),
            ForeColor = Color.FromArgb(20, 46, 70)
        };
    }

    private async Task KategorileriYukleAsync()
    {
        try
        {
            var kategoriler = await ArizaBildirimApiClient
                .KategorilerAsync(_oturum);

            if(IsDisposed)return;
            _kategori.DisplayMember = "Ad";
            _kategori.ValueMember = "Id";
            _kategori.Items.AddRange(kategoriler.Cast<object>().ToArray());KaroKur(kategoriler);
            _kategori.SelectedIndex = -1;

            _kaydet.Enabled = kategoriler.Count > 0;
            _oneri.Enabled = kategoriler.Count > 0;
        }
        catch
        {
            XtraMessageBox.Show("Kategoriler yüklenemedi.");
        }
    }

    private bool MetinGecerliMi()
    {
        if (string.IsNullOrWhiteSpace(_baslik.Text) ||
            string.IsNullOrWhiteSpace(_aciklama.Text))
        {
            XtraMessageBox.Show(
                "Başlık ve açıklama alanlarını doldurun.");

            return false;
        }

        return true;
    }
    private async Task OneriAlAsync(bool otomatik)
    {
        _oneriIstek?.Cancel();
        if(IsDisposed || _kaydediliyor || !_oneri.Enabled) return;
        string baslik=_baslik.Text.Trim(), aciklama=_aciklama.Text.Trim();
        if(string.IsNullOrWhiteSpace(baslik)||string.IsNullOrWhiteSpace(aciklama))
        { if(!otomatik)MetinGecerliMi();_sonuc.Text="Başlık ve açıklama yazıldığında öneri hazırlanır.";return; }
        using var ct=new CancellationTokenSource();_oneriIstek=ct;
        try
        {
            if(otomatik)await Task.Delay(850,ct.Token);
            if(IsDisposed||ct.IsCancellationRequested)return;
            _sonuc.Text="Yapay zekâ önerileri hazırlanıyor…";
            var k=ArizaBildirimApiClient.KategoriTahminAsync(_oturum,baslik,aciklama,ct.Token);
            var o=ArizaBildirimApiClient.OncelikTahminAsync(_oturum,baslik,aciklama,ct.Token);
            await Task.WhenAll(k,o);
            if(IsDisposed||ct.IsCancellationRequested||_kaydediliyor||_baslik.Text.Trim()!=baslik||_aciklama.Text.Trim()!=aciklama)return;
            var kategori=await k;var oncelik=await o;
            if(!_kategoriElle && kategori.OneriVar && kategori.KategoriId.HasValue)_kategori.SelectedItem=_kategori.Items.Cast<KategoriSecenek>().FirstOrDefault(z=>z.Id==kategori.KategoriId.Value);
            if(!_oncelikElle && oncelik.OncelikId is >=1 and <=4)_oncelik.SelectedIndex=oncelik.OncelikId-1;
            _sonuc.Text=$"Önerilen kategori: {kategori.Kategori??"Öneri yok"}\nÖnerilen öncelik: {oncelik.Oncelik} · {oncelik.Gerekce}";
        }
        catch(OperationCanceledException)when(ct.IsCancellationRequested){}
        catch{if(!IsDisposed&&!ct.IsCancellationRequested)_sonuc.Text="Öneri alınamadı. Elle seçim yapabilirsiniz.";}
        finally{if(ReferenceEquals(_oneriIstek,ct)){_oneriIstek=null;}}
    }
    private async Task<bool> BenzerArizaKontrolAsync(
    string baslik, string aciklama)
    {
        try
        {
            var arizalar = await ArizaBildirimApiClient
                .BenzerArizalariGetirAsync(
                    _oturum, baslik, aciklama);

            if (arizalar.Count == 0)
                return true;

            string liste = string.Join(
                Environment.NewLine,
                arizalar.Select(x =>
                    $"#{x.ArizaId} - {x.Baslik}"));

            var cevap = XtraMessageBox.Show(
                "Daha önce bildirdiğiniz benzer arızalar bulundu:\n\n" +
                liste +
                "\n\nYine de yeni arıza oluşturmak ister misiniz?",
                "Benzer arıza bulundu",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            return cevap == DialogResult.Yes;
        }
        catch
        {
            var cevap = XtraMessageBox.Show(
                "Benzer arıza kontrolü yapılamadı.\n" +
                "Arızayı yine de bildirmek ister misiniz?",
                "Benzer arıza kontrolü",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            return cevap == DialogResult.Yes;
        }
    }
    private async Task KaydetAsync()
    {
        if (_kaydediliyor) return;
        if (!MetinGecerliMi())
            return;

        if (_kategori.SelectedItem is not KategoriSecenek kategori)
        {
            XtraMessageBox.Show("Lütfen kategori seçin.");
            return;
        }

        _kaydet.Enabled = false;
        _oneri.Enabled = false;
        _kaydediliyor = true;
        _oneriIstek?.Cancel();
        _baslik.Enabled = _aciklama.Enabled = _kategori.Enabled = _oncelik.Enabled = false;
        _fotografAlan.Enabled = false;
        _ilerleme.Value = 0;
        _ilerleme.Visible = _fotografYollari.Count > 0;

        var secilenFotograflar = _fotografYollari.ToArray();

        try
        {
            string baslik = _baslik.Text.Trim();
            string aciklama = _aciklama.Text.Trim();
            int oncelik = _oncelik.SelectedIndex + 1;

            if (!await BenzerArizaKontrolAsync(baslik, aciklama))
                return;

            var sonuc = await ArizaBildirimApiClient.KaydetAsync(
                _oturum,
                baslik,
                aciklama,
                kategori.Id,
                oncelik);

            if (!sonuc.Basarili)
            {
                XtraMessageBox.Show(sonuc.Mesaj);
                return;
            }

            int yuklenen = 0;

            if (sonuc.ArizaId.HasValue)
            {
                int denenen = 0;
                foreach (string dosya in secilenFotograflar)
                {
                    try
                    {
                        var fotografSonucu =
                            await FotografApiClient.YukleAsync(
                                _oturum,
                                sonuc.ArizaId.Value,
                                dosya);

                        if (fotografSonucu.Basarili)
                            yuklenen++;
                    }
                    catch
                    {
                        // Arıza kaydı korunur.
                    }
                    _ilerleme.Value = ++denenen * 100 / secilenFotograflar.Length;
                }
            }

            string mesaj = sonuc.Mesaj + (sonuc.ArizaId.HasValue ? $"\nTakip numarası: #{sonuc.ArizaId.Value}" : "");

            if (secilenFotograflar.Length > 0)
            {
                mesaj += $"\n\n{yuklenen}/{secilenFotograflar.Length} fotoğraf yüklendi.";

                if (yuklenen < secilenFotograflar.Length)
                    mesaj += "\nBazı fotoğraflar yüklenemedi.";
            }

            XtraMessageBox.Show(mesaj);

            if (TopLevel) DialogResult = DialogResult.OK;
            else
            {
                Temizle();
                SayfaTamamlandi?.Invoke(this, true);
            }
        }
        catch
        {
            XtraMessageBox.Show(
                "Arıza kaydedilemedi. Bağlantınızı kontrol edin.");
        }
        finally
        {
            _baslik.Enabled = _aciklama.Enabled = _kategori.Enabled = _oncelik.Enabled = true;
            _kaydet.Enabled = true;
            _oneri.Enabled = true;
            _kaydediliyor = false;
            _fotografAlan.Enabled = true;
            _ilerleme.Visible = false;
        }
    }

    private void Temizle()
    {
        _oneriIstek?.Cancel();
        _kategoriElle = _oncelikElle = false;
        _baslik.Text = _aciklama.Text = "";
        _kategori.SelectedIndex = -1;
        _oncelik.SelectedIndex = 1;
        _fotografYollari.Clear();
        FotograflariGoster();
        _sonuc.Text = "Kategori ve öncelik önerisi burada gösterilecek.";
    }

    private void FotoKontrolleriniTemizle()
    {
        foreach (Control kart in _fotografAlan.Controls.Cast<Control>().ToArray())
        {
            foreach (var pb in kart.Controls.OfType<PictureBox>())
            {
                pb.Image?.Dispose(); pb.Image = null;
            }
            _ipucu.SetToolTip(kart,null);
            _fotografAlan.Controls.Remove(kart);
            kart.Dispose();
        }
    }

    private static Bitmap Onizleme(string dosya, int enBuyuk)
    {
        using var akis = File.OpenRead(dosya);
        using var image = Image.FromStream(akis, true, true);
        if (image.Width > 10000 || image.Height > 10000 || (long)image.Width * image.Height > 30000000)
            throw new InvalidOperationException("Fotoğrafın çözünürlüğü çok yüksek.");
        double oran = Math.Min(1, (double)enBuyuk / Math.Max(image.Width, image.Height));
        return new Bitmap(image, Math.Max(1, (int)(image.Width * oran)), Math.Max(1, (int)(image.Height * oran)));
    }

    private void FotoBoyut(){
        int adet=Math.Max(1,_fotografAlan.Controls.Count);
        int w=Math.Max(72,(_fotografAlan.ClientSize.Width-4)/adet-6);
        int h=Math.Max(66,_fotografAlan.ClientSize.Height-10);
        foreach(Control k in _fotografAlan.Controls)k.Size=new Size(w,h);
    }

    private void FotograflariGoster()
    {
        FotoKontrolleriniTemizle();
        _fotoSayac.Text = $"{_fotografYollari.Count}/{FotografSiniri}";
        foreach (string yol in _fotografYollari.ToArray())
        {
            var kart = new Panel { Width = 205, Height = 142, Tag = YurtTema.Kart, Padding = new Padding(4) };
            var resim = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, Cursor = Cursors.Hand };
            try { resim.Image = Onizleme(yol, 420); } catch { }
            resim.Disposed += (_, _) => resim.Image?.Dispose();
            resim.Click += (_, _) =>
            {
                try
                {
                    using var f = new YurtFormu { Text = Path.GetFileName(yol), ClientSize = new Size(860, 620), StartPosition = FormStartPosition.CenterParent };
                    using var buyuk = Onizleme(yol, 1400);
                    var pb = new PictureBox { Dock = DockStyle.Fill, Image = buyuk, SizeMode = PictureBoxSizeMode.Zoom };
                    f.Controls.Add(pb); f.ShowDialog(this); pb.Image = null;
                }
                catch { XtraMessageBox.Show("Fotoğraf açılamadı."); }
            };
            var sil = new YdButon { Dock = DockStyle.Bottom, Height = 28, Text = "Kaldır" };
            sil.Click += (_, _) => { if (_kaydediliyor) return; _fotografYollari.Remove(yol); FotograflariGoster(); };
            kart.Controls.Add(resim); kart.Controls.Add(sil);
            _fotografAlan.Controls.Add(kart);
        }
        if (_fotografYollari.Count < FotografSiniri)
        {
            var ekle=new SecimKarti(_fotografYollari.Count>0?"Ekle":"Dosya seç veya sürükle","bulut",FotografSec){Dock=DockStyle.None};
            _ipucu.SetToolTip(ekle,"İsteğe bağlı · JPG veya PNG · En fazla 5 MB");
            ekle.AllowDrop=true;
            ekle.DragEnter+=(_,e)=>e.Effect=e.Data?.GetDataPresent(DataFormats.FileDrop)==true?DragDropEffects.Copy:DragDropEffects.None;
            ekle.DragDrop+=(_,e)=>{if(e.Data?.GetData(DataFormats.FileDrop) is string[] yollar)FotograflariEkle(yollar);};
            
            _fotografAlan.Controls.Add(ekle);
        }
        FotoBoyut();
        if (IsHandleCreated && !IsDisposed) YurtTema.Uygula(this);
    }

    private void FotografSec()
    {
        if (_kaydediliyor || _fotografYollari.Count >= FotografSiniri) return;
        using var pencere = new System.Windows.Forms.OpenFileDialog
        {
            Title = "Arıza fotoğraflarını seçin (Ctrl ile birden fazla seçebilirsiniz)",
            Filter = "Görseller|*.jpg;*.jpeg;*.png", Multiselect = true, CheckFileExists = true
        };
        if (pencere.ShowDialog(this) != DialogResult.OK) return;
        FotograflariEkle(pencere.FileNames);
    }

    private void FotograflariEkle(IEnumerable<string> yollar)
    {
        if(_kaydediliyor)return;
        var yeni = yollar.Where(x => !_fotografYollari.Contains(x, StringComparer.OrdinalIgnoreCase)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (yeni.Count + _fotografYollari.Count > FotografSiniri)
        {
            XtraMessageBox.Show($"En fazla {FotografSiniri} fotoğraf ekleyebilirsiniz. Kalan: {FotografSiniri - _fotografYollari.Count}.");
            return;
        }
        foreach (var dosya in yeni)
        {
            try
            {
                if (!new[]{".jpg",".jpeg",".png"}.Contains(Path.GetExtension(dosya),StringComparer.OrdinalIgnoreCase)||new FileInfo(dosya).Length is <=0 or > 5 * 1024 * 1024)
                    throw new InvalidOperationException("Her fotoğraf en fazla 5 MB olabilir.");
                using var test = Onizleme(dosya, 200);
            }
            catch { XtraMessageBox.Show($"{Path.GetFileName(dosya)} geçersiz, çok büyük veya okunamıyor."); return; }
        }
        _fotografYollari.AddRange(yeni);
        FotograflariGoster();
    }
}
