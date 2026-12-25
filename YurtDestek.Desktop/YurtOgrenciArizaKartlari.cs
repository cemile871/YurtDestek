using System.Drawing;
using System.Windows.Forms;
using DevExpress.XtraEditors;

namespace YurtDestek.Desktop;

internal sealed class YurtOgrenciArizaKartlari : YurtFormu
{
    private readonly OturumBilgisi _oturum;private readonly YurtKartAkisi _akis=new();
    private readonly Label _bilgi=YurtModern.Metin("",11,false,true);
    private readonly System.Windows.Forms.CheckBox _tablo=new(){Text="Tablo görünümü",AutoSize=true,Margin=new Padding(12,12,0,0)};
    private readonly DevExpress.XtraGrid.GridControl _grid=new(){Dock=DockStyle.Fill,Visible=false};
    private sealed record Satir(int Id,string Baslik,string Kategori,DateTime Tarih,string Durum,string Oncelik,string Detay,string Islem);
    private readonly TextEdit _ara=new(){Width=240};
    private readonly System.Windows.Forms.ComboBox _durum=new(){Width=190,DropDownStyle=ComboBoxStyle.DropDownList};
    private readonly SimpleButton _onceki,_sonraki;
    private CancellationTokenSource? _istek;private int _sayfa;private const int Boyut=25;
    internal YurtOgrenciArizaKartlari(OturumBilgisi oturum)
    {
        _oturum=oturum;
        var p=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,Padding=new Padding(24)};
        foreach(var h in new[]{52,56})p.RowStyles.Add(new RowStyle(SizeType.Absolute,h));
        p.RowStyles.Add(new RowStyle(SizeType.Percent,100));p.RowStyles.Add(new RowStyle(SizeType.Absolute,52));
        p.Controls.Add(YurtModern.Metin("Arızalarım",25,true),0,0);
        var f=YurtModern.Araclar();_durum.Items.AddRange(new object[]{"Tüm arızalar","Aktif arızalar","Çözülmüş / kapalı","48 saati aşan","İşlemde","Atama bekleyen","Tekrar açılanlar"});_durum.SelectedIndex=0;
        _ara.Properties.NullValuePrompt="Başlık veya takip no";_ara.Properties.MaxLength=200;_ara.Properties.AutoHeight=false;_ara.Height=42;
        f.Controls.Add(new Alan7(_durum,230,"\uE71C"));f.Controls.Add(new Alan7(_ara,252,"\uE721"));f.Controls.Add(new Alan7(_tablo,205,""));p.Controls.Add(f,0,1);
        var alan=new Panel{Dock=DockStyle.Fill};alan.Controls.Add(_akis);alan.Controls.Add(_grid);p.Controls.Add(alan,0,2);
        var view=new DevExpress.XtraGrid.Views.Grid.GridView(_grid);_grid.MainView=view;
        view.OptionsBehavior.Editable=false;
        foreach(var x in new[]{("Id","No",65),("Baslik","Arıza",250),("Kategori","Kategori",160),("Tarih","Bildirim tarihi",180),("Durum","Durum",165),("Oncelik","Öncelik",115),("Detay","Detay",96),("Islem","İşlemler",160)})
            view.Columns.AddVisible(x.Item1,x.Item2).Width=x.Item3;
        view.Columns["Tarih"].DisplayFormat.FormatType=DevExpress.Utils.FormatType.DateTime;
        view.Columns["Tarih"].DisplayFormat.FormatString="dd.MM.yyyy HH:mm";
        YurtTablo.Uyarla(_grid,view,false);
        view.OptionsCustomization.AllowSort=false;
        view.RowCellClick+=(_,e)=>{
            if(e.RowHandle<0 || view.GetRow(e.RowHandle) is not Satir row)return;
            if(e.Column.FieldName=="Islem")_ = Islem(row.Id);else if(e.Column.FieldName=="Detay")Detay(row.Id);
        };
        _tablo.CheckedChanged+=(_,_)=>{_akis.Visible=!_tablo.Checked;_grid.Visible=_tablo.Checked;};
        var alt=YurtModern.Araclar();_bilgi.Dock=DockStyle.None;_bilgi.Width=260;_bilgi.Height=42;alt.Controls.Add(_bilgi);
        _onceki=YurtModern.Buton("‹ Önceki",()=>{_sayfa=Math.Max(0,_sayfa-1);_ = Yukle();},false,100);
        _sonraki=YurtModern.Buton("Sonraki ›",()=>{_sayfa++;_ = Yukle();},false,100);alt.Controls.Add(_onceki);alt.Controls.Add(_sonraki);p.Controls.Add(alt,0,3);
        Controls.Add(p);_ara.EditValueChanged+=(_,_)=>{_sayfa=0;_ = Yukle(true);};_durum.SelectedIndexChanged+=(_,_)=>{_sayfa=0;_ = Yukle();};
        Shown+=async(_,_)=>await Yukle();Disposed+=(_,_)=>_istek?.Cancel();
    }
    internal override async void OtomatikGuncelle()
    {
        var pos=_akis.AutoScrollPosition;
        await Yukle(sessiz:true);
        if(!IsDisposed)_akis.AutoScrollPosition=new Point(0,-pos.Y);
    }
    internal override async void SayfaYenidenAcildi()=>await Yukle();
    internal void FiltreSec(int i){
        _sayfa=0;_ara.Text="";
        if(_durum.SelectedIndex!=i)_durum.SelectedIndex=i;else _=Yukle();
    }
    private async Task Yukle(bool bekle=false,bool sessiz=false)
    {
        if(IsDisposed)return;_istek?.Cancel();using var ct=new CancellationTokenSource();_istek=ct;
        if(!sessiz)_onceki.Enabled=_sonraki.Enabled=false;
        try{
            if(bekle)await Task.Delay(350,ct.Token);
            int durum=_durum.SelectedIndex switch{1=>1,2=>3,3=>5,4=>2,5=>7,6=>10,_=>0};
            var v=await ArizaApiClient.SayfaAsync(_oturum,_sayfa,durum,0,2,"","","",_ara.Text.Trim(),ct.Token,Boyut);
            if(IsDisposed||ct.IsCancellationRequested||Ayni(v,sessiz && !_bilgi.Text.Contains("hatası")))return;_sayfa=v.Sayfa;
            int pos=(_grid.MainView as DevExpress.XtraGrid.Views.Grid.GridView)?.TopRowIndex??0;
            _grid.DataSource=v.Kayitlar.Select(x=>new Satir(x.Id,x.Baslik,x.Kategori,x.OlusturmaTarihi.ToLocalTime(),YurtTema.DurumMetni(x.Durum),YurtTema.OncelikMetni(x.Oncelik),"Detay ›",x.Durum==YurtDestek.Core.Enums.ArizaDurumu.Cozuldu?"★ Değerlendir":"İşlemler ›")).ToList();
            if(sessiz && pos>=0 && pos<v.Kayitlar.Count && _grid.MainView is DevExpress.XtraGrid.Views.Grid.GridView tablo)tablo.TopRowIndex=pos;
            _akis.SuspendLayout();
            try{_akis.Temizle();
                foreach(var x in v.Kayitlar)_akis.Ekle(YurtModern.ArizaKart(x,()=>Detay(x.Id),()=>_ = Islem(x.Id),x.Durum==YurtDestek.Core.Enums.ArizaDurumu.Cozuldu),144);
                if(v.Kayitlar.Count==0)_akis.Ekle(YurtModern.Metin("Bu filtreye uygun arıza bulunamadı.",14,true),60);
            }finally{_akis.ResumeLayout();}
            _bilgi.Text=$"{v.FiltreliToplam} kayıt · Sayfa {_sayfa+1}/{Math.Max(1,(v.FiltreliToplam+Boyut-1)/Boyut)}";
            _onceki.Enabled=_sayfa>0;_sonraki.Enabled=(_sayfa+1)*Boyut<v.FiltreliToplam;YurtTema.Uygula(this);
        }catch(OperationCanceledException)when(ct.IsCancellationRequested){}
        catch{if(!IsDisposed&&!ct.IsCancellationRequested)_bilgi.Text="Bağlantı hatası. Yeniden deneyin.";}
        finally{if(ReferenceEquals(_istek,ct))_istek=null;}
    }
    private void Detay(int id){using var f=new ArizaDetayFormu(_oturum,id);f.ShowDialog(this);}
    private async Task Islem(int id)
    {
        try{var a=await ArizaDetayApiClient.ArizaGetirAsync(_oturum,id);if(IsDisposed)return;using var f=new ArizaIslemFormu(_oturum,a);if(f.ShowDialog(this)==DialogResult.OK)await Yukle();}
        catch{if(!IsDisposed)_bilgi.Text="Arıza işlemi açılamadı.";}
    }
}
