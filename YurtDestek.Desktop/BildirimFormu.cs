using DevExpress.XtraEditors;
using System.Drawing;
using System.Windows.Forms;

namespace YurtDestek.Desktop;

public class BildirimFormu : XtraForm
{
    private readonly OturumBilgisi _oturum;

    private readonly Label _baslik = new();

    private readonly System.Windows.Forms.ListBox _liste = new();

    private readonly MemoEdit _mesaj = new();

    private readonly TableLayoutPanel _govde = new();

    public BildirimFormu(OturumBilgisi oturum)
    {
        _oturum = oturum;

        Text = "YurtDestek | Bildirimler";
        ClientSize = new Size(750, 550);
        MinimumSize = new Size(650, 450);
        StartPosition = FormStartPosition.CenterParent;

        _govde.Dock = DockStyle.Fill;
        _govde.ColumnCount = 1;
        _govde.RowCount = 4;
        _govde.Padding = new Padding(20);
        _govde.BackColor = Color.FromArgb(240, 244, 248);

        _govde.RowStyles.Add(new RowStyle(SizeType.Absolute, 55));
        _govde.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _govde.RowStyles.Add(new RowStyle(SizeType.Absolute, 130));
        _govde.RowStyles.Add(new RowStyle(SizeType.Absolute, 55));

        _baslik.Text = "Bildirimler";
        _baslik.Dock = DockStyle.Fill;
        _baslik.Font = new Font("Segoe UI", 22, FontStyle.Bold);
        _baslik.ForeColor = Color.FromArgb(20, 46, 70);

        _govde.Controls.Add(_baslik, 0, 0);

        _liste.Dock = DockStyle.Fill;
        _liste.Font = new Font("Segoe UI", 12);
        _liste.DisplayMember = "Gorunum";

        _liste.SelectedIndexChanged += (_, _) =>
        {
            if (_liste.SelectedItem is BildirimKaydi bildirim)
            {
                _mesaj.Text =
                    $"{bildirim.Baslik}\n" +
                    $"{bildirim.Tarih.ToLocalTime():dd.MM.yyyy HH:mm}\n\n" +
                    bildirim.Mesaj;
            }
        };

        _govde.Controls.Add(_liste, 0, 1);

        _mesaj.Dock = DockStyle.Fill;
        _mesaj.Properties.ReadOnly = true;
        _mesaj.Properties.Appearance.Font =
            new Font("Segoe UI", 11);

        _govde.Controls.Add(_mesaj, 0, 2);

        var butonlar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill
        };

        var yenile = ButonOlustur("Yenile", YukleAsync);

        var okundu = ButonOlustur("Okundu işaretle", async () =>
        {
            if (_liste.SelectedItem is BildirimKaydi secilen)
            {
                await BildirimApiClient.OkunduAsync(
                    _oturum, secilen.Id);

                await YukleAsync();
            }
        });

        var tumu = ButonOlustur("Tümü okundu", async () =>
        {
            await BildirimApiClient.TumunuOkuAsync(_oturum);
            await YukleAsync();
        });

        butonlar.Controls.Add(yenile);
        butonlar.Controls.Add(okundu);
        butonlar.Controls.Add(tumu);

        _govde.Controls.Add(butonlar, 0, 3);

        Controls.Add(_govde);

        Shown += async (_, _) => await GuvenliCalistirAsync(YukleAsync);
    }

    private SimpleButton ButonOlustur(
        string metin, Func<Task> islem)
    {
        var buton = new SimpleButton
        {
            Text = metin,
            Size = new Size(150, 40)
        };

        buton.Click += async (_, _) =>
            await GuvenliCalistirAsync(islem);

        return buton;
    }

    private async Task GuvenliCalistirAsync(Func<Task> islem)
    {
        _govde.Enabled = false;

        try
        {
            await islem();
        }
        catch
        {
            XtraMessageBox.Show("Bildirim işlemi gerçekleştirilemedi.");
        }
        finally
        {
            if (!IsDisposed)
                _govde.Enabled = true;
        }
    }

    private async Task YukleAsync()
    {
        var bildirimler =
            await BildirimApiClient.ListeleAsync(_oturum);

        if (IsDisposed)
            return;

        int okunmamis = bildirimler.Count(x => !x.OkunduMu);

        _baslik.Text = $"Bildirimler ({okunmamis} yeni)";

        _mesaj.Text = bildirimler.Count == 0
            ? "Henüz bildiriminiz yok."
            : "";

        _liste.DataSource = bildirimler
            .OrderBy(x => x.OkunduMu)
            .ThenByDescending(x => x.Tarih)
            .ToList();
    }
}