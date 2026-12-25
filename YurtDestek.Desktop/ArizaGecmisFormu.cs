using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using System;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using YurtDestek.Core.Enums;

namespace YurtDestek.Desktop;

public record ArizaGecmisKaydi(
    int Id, ArizaDurumu? EskiDurum, ArizaDurumu YeniDurum,
    string Aciklama, DateTime Tarih);

public class ArizaGecmisFormu : YurtFormu
{
    private readonly OturumBilgisi _oturum;
    private readonly int _arizaId;
    private readonly YurtKartAkisi _akis = new();
    private bool _yukleniyor;

    public ArizaGecmisFormu(OturumBilgisi oturum, int arizaId)
    {
        _oturum = oturum;
        _arizaId = arizaId;
        Text = "YurtDestek | Arıza işlem geçmişi";
        ClientSize = new Size(950, 540);
        MinimumSize = new Size(720, 400);
        StartPosition = FormStartPosition.CenterParent;

        var govde = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3,
            Padding = new Padding(18),
            BackColor = Color.FromArgb(240, 244, 248)
        };
        govde.RowStyles.Add(new RowStyle(SizeType.Absolute, 55));
        govde.RowStyles.Add(new RowStyle(SizeType.Absolute, 45));
        govde.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(govde);

        govde.Controls.Add(new Label
        {
            Text = $"#{arizaId} | İşlem geçmişi",
            Font = new Font("Segoe UI", 21, FontStyle.Bold),
            ForeColor = Color.FromArgb(20, 46, 70),
            Dock = DockStyle.Fill
        }, 0, 0);

        var araclar = new FlowLayoutPanel { Dock = DockStyle.Fill };
        var kapat = new YdButon { Text = "Kapat", Size = new Size(120, 35) };
        kapat.Click += (_, _) => Close();
        araclar.Controls.Add(kapat);
        govde.Controls.Add(araclar, 0, 1);

        govde.Controls.Add(_akis, 0, 2);
        var timer=new System.Windows.Forms.Timer{Interval=Tercih.Sure};
        timer.Tick+=async(_,_)=>{if(Tercih.Uygun(this) && _akis.AutoScrollPosition.Y==0) await YukleAsync(true);};
        Disposed+=(_,_)=>timer.Dispose();
        Shown += async (_, _) => {await YukleAsync();if(!IsDisposed)timer.Start();};
    }

    // Ortak detay formuna bağlanır: öğrenci yalnız kendi arızasını görebilir;
    // erişim yetkisi her istekte mevcut API tarafından doğrulanır.
    public static void DetayaBagla(Form detay, OturumBilgisi oturum, int arizaId)
    {
        detay.Shown += (_, _) =>
        {
            if (detay.Controls.ContainsKey("YurtDestekGecmisAraclari")) return;
            var panel = new Panel
            {
                Name = "YurtDestekGecmisAraclari",
                Dock = DockStyle.Bottom, Height = 52, Padding = new Padding(12, 5, 12, 5)
            };
            var buton = new YdButon { Text = "İşlem geçmişini görüntüle", Dock = DockStyle.Fill };
            buton.Click += (_, _) =>
            {
                using var gecmis = new ArizaGecmisFormu(oturum, arizaId);
                gecmis.ShowDialog(detay);
            };
            panel.Controls.Add(buton);
            detay.Controls.Add(panel);
            panel.SendToBack();
            YurtTema.Uygula(detay);
        };
    }

    private static string DurumMetni(ArizaDurumu? durum) => durum switch
    {
        ArizaDurumu.Bildirildi => "Bildirildi",
        ArizaDurumu.Inceleniyor => "İnceleniyor",
        ArizaDurumu.PersonelAtandi => "Personel atandı",
        ArizaDurumu.Islemde => "İşlemde",
        ArizaDurumu.Cozuldu => "Çözüldü",
        ArizaDurumu.Kapatildi => "Kapatıldı",
        ArizaDurumu.TekrarAcildi => "Tekrar açıldı",
        ArizaDurumu.IptalEdildi => "İptal edildi",
        null => "—",
        _ => durum.ToString() ?? "—"
    };

    private async Task YukleAsync(bool sessiz=false)
    {
        if (_yukleniyor) return;
        _yukleniyor = true;
        try
        {
            var kayitlar = await YonetimApiClient.ListeleAsync<ArizaGecmisKaydi>(
                _oturum, $"api/ariza-yonetim/{_arizaId}/gecmis");
            if (IsDisposed || Disposing) return;
            if(Ayni(kayitlar,sessiz))return;
            _akis.Temizle();
            foreach(var x in kayitlar.OrderBy(x=>x.Tarih).ThenBy(x=>x.Id))
            {
                var kart=YurtModern.Kart(3,32,28);
                var bas=YurtModern.Metin("●  "+DurumMetni(x.YeniDurum),15,true);bas.Tag=YurtModern.DurumTag(x.YeniDurum);
                kart.Controls.Add(bas,0,0);kart.Controls.Add(YurtModern.Metin(YurtModern.Tarih(x.Tarih)+"  ·  Önceki: "+DurumMetni(x.EskiDurum),11,false,true),0,1);
                kart.Controls.Add(YurtModern.Metin(x.Aciklama,11),0,2);_akis.Ekle(kart,153);
            }
            if(kayitlar.Count==0)_akis.Ekle(YurtModern.Metin("Henüz işlem geçmişi yok."),50);
            YurtTema.Uygula(this);
        }
        catch
        {
            if (!sessiz && !IsDisposed && !Disposing)
                XtraMessageBox.Show("İşlem geçmişi alınamadı. Bağlantınızı ve erişim yetkinizi kontrol edin.");
        }
        finally
        {
            _yukleniyor = false;
        }
    }
}
