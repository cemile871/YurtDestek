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
    private readonly GridControl _grid = new();
    private readonly SimpleButton _yenile = new() { Text = "Yenile" };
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
        _yenile.Size = new Size(120, 35);
        araclar.Controls.Add(_yenile);
        var kapat = new SimpleButton { Text = "Kapat", Size = new Size(120, 35) };
        kapat.Click += (_, _) => Close();
        araclar.Controls.Add(kapat);
        govde.Controls.Add(araclar, 0, 1);

        var view = new GridView(_grid);
        _grid.MainView = view;
        _grid.Dock = DockStyle.Fill;
        view.OptionsBehavior.Editable = false;
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsView.ColumnAutoWidth = false;
        view.Columns.AddVisible("Tarih", "Tarih ve saat").Width = 145;
        view.Columns.AddVisible("EskiDurum", "Önceki durum").Width = 125;
        view.Columns.AddVisible("YeniDurum", "Yeni durum").Width = 125;
        view.Columns.AddVisible("Aciklama", "İşlem açıklaması").Width = 450;
        govde.Controls.Add(_grid, 0, 2);
        _yenile.Click += async (_, _) => await YukleAsync();
        Shown += async (_, _) => await YukleAsync();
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
            var buton = new SimpleButton { Text = "İşlem geçmişini görüntüle", Dock = DockStyle.Fill };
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

    private async Task YukleAsync()
    {
        if (_yukleniyor) return;
        _yukleniyor = true;
        _yenile.Enabled = false;
        try
        {
            var kayitlar = await YonetimApiClient.ListeleAsync<ArizaGecmisKaydi>(
                _oturum, $"api/ariza-yonetim/{_arizaId}/gecmis");
            if (IsDisposed || Disposing) return;
            _grid.DataSource = kayitlar.OrderBy(x => x.Tarih).ThenBy(x => x.Id)
                .Select(x => new
                {
                    Tarih = (x.Tarih.Kind == DateTimeKind.Unspecified
                        ? DateTime.SpecifyKind(x.Tarih, DateTimeKind.Utc)
                        : x.Tarih).ToLocalTime().ToString("dd.MM.yyyy HH:mm"),
                    EskiDurum = DurumMetni(x.EskiDurum),
                    YeniDurum = DurumMetni(x.YeniDurum),
                    x.Aciklama
                }).ToList();
        }
        catch
        {
            if (!IsDisposed && !Disposing)
                XtraMessageBox.Show("İşlem geçmişi alınamadı. Bağlantınızı ve erişim yetkinizi kontrol edin.");
        }
        finally
        {
            _yukleniyor = false;
            if (!IsDisposed && !Disposing) _yenile.Enabled = true;
        }
    }
}
