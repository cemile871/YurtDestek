using DevExpress.XtraEditors;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace YurtDestek.Desktop;

public class ArizaDetayFormu : YurtFormu
{
    private readonly OturumBilgisi _oturum;
    private readonly int _arizaId;

    private readonly Label _baslik = new();
    private readonly Label _bilgiler = new();
    private readonly MemoEdit _aciklama = new();

    private readonly System.Windows.Forms.ListBox
        _fotograflar = new();

    private readonly PictureBox _resim = new();
    private readonly Label _fotoBilgi = new();

    private int _fotoIstekNo;

    public ArizaDetayFormu(OturumBilgisi oturum, int arizaId)
    {
        ArizaGecmisFormu.DetayaBagla(this, oturum, arizaId);
        _oturum = oturum;
        _arizaId = arizaId;

        Text = "YurtDestek | Arıza detayı";
        ClientSize = new Size(980, 680);
        MinimumSize = new Size(750, 500);
        StartPosition = FormStartPosition.CenterParent;

        var govde = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            Padding = new Padding(20),
            BackColor = Color.FromArgb(240, 244, 248)
        };

        govde.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        govde.RowStyles.Add(new RowStyle(SizeType.Absolute, 45));
        govde.RowStyles.Add(new RowStyle(SizeType.Absolute, 110));
        govde.RowStyles.Add(new RowStyle(SizeType.Absolute, 45));
        govde.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _baslik.Dock = DockStyle.Fill;
        _baslik.Font = new Font("Segoe UI", 22, FontStyle.Bold);
        _baslik.ForeColor = Color.FromArgb(20, 46, 70);
        _baslik.Text = "Arıza yükleniyor...";

        govde.Controls.Add(_baslik, 0, 0);

        _bilgiler.Dock = DockStyle.Fill;
        _bilgiler.Font = new Font("Segoe UI", 11);

        govde.Controls.Add(_bilgiler, 0, 1);

        _aciklama.Dock = DockStyle.Fill;
        _aciklama.Properties.ReadOnly = true;
        _aciklama.Properties.Appearance.Font =
            new Font("Segoe UI", 11);

        govde.Controls.Add(_aciklama, 0, 2);

        _fotoBilgi.Text = "Arıza fotoğrafları";
        _fotoBilgi.Dock = DockStyle.Fill;
        _fotoBilgi.Font = new Font("Segoe UI", 14, FontStyle.Bold);

        govde.Controls.Add(_fotoBilgi, 0, 3);

        var fotoPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };

        fotoPanel.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 24));

        fotoPanel.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 76));

        _fotograflar.Dock = DockStyle.Fill;
        _fotograflar.FormattingEnabled = true;
        _fotograflar.Format += (_, e) =>
        {
            if (e.ListItem is FotografListeKaydi f)
                e.Value = "Fotoğraf #" + f.Id;
        };

        _fotograflar.SelectedIndexChanged += async (_, _) =>
            await FotografGosterAsync();

        _resim.Dock = DockStyle.Fill;
        _resim.SizeMode = PictureBoxSizeMode.Zoom;
        _resim.BackColor = Color.White;

        fotoPanel.Controls.Add(_fotograflar, 0, 0);
        fotoPanel.Controls.Add(_resim, 1, 0);

        govde.Controls.Add(fotoPanel, 0, 4);

        Controls.Add(govde);

        Shown += async (_, _) => await BilgileriYukleAsync();

        FormClosed += (_, _) =>
        {
            _fotoIstekNo++;
            _resim.Image?.Dispose();
            _resim.Image = null;
        };
    }

    private async Task BilgileriYukleAsync()
    {
        try
        {
            var ariza = await ArizaDetayApiClient
                .ArizaGetirAsync(_oturum, _arizaId);

            if (IsDisposed)
                return;

            _baslik.Text = $"#{ariza.Id} - {ariza.Baslik}";

            _bilgiler.Text =
                $"Kategori: {ariza.Kategori}   |   " +
                $"Durum: {YurtTema.DurumMetni(ariza.Durum)}   |   " +
                $"Öncelik: {YurtTema.OncelikMetni(ariza.Oncelik)}";

            _aciklama.Text = ariza.Aciklama;

            var fotograflar = await ArizaDetayApiClient
                .FotograflariGetirAsync(_oturum, _arizaId);

            if (IsDisposed)
                return;

            _fotoBilgi.Text =
                $"Arıza fotoğrafları ({fotograflar.Count})";

            _fotograflar.DataSource = fotograflar;

            if (fotograflar.Count == 0)
                _fotoBilgi.Text = "Bu arızaya fotoğraf eklenmemiş.";
            if(fotograflar.Count==0 && _fotograflar.Parent!=null) {
                _fotograflar.Parent.Visible=false;
                if(WindowState==FormWindowState.Normal){MinimumSize=new Size(600,400);Height=435;}
            }
        }
        catch
        {
            if (!IsDisposed)
                XtraMessageBox.Show("Arıza bilgileri yüklenemedi.");
        }
    }

    private async Task FotografGosterAsync()
    {
        int istekNo = ++_fotoIstekNo;

        if (_fotograflar.SelectedItem is not FotografListeKaydi foto)
            return;

        try
        {
            var veri = await ArizaDetayApiClient
                .FotografGetirAsync(_oturum, foto.Id);

            if (IsDisposed || istekNo != _fotoIstekNo)
                return;

            using var akis = new MemoryStream(veri);
            using var goruntu = Image.FromStream(akis);

            if (goruntu.Width > 6000 || goruntu.Height > 6000)
            {
                XtraMessageBox.Show(
                    "Fotoğraf önizleme için çok büyük.");

                return;
            }

            var yeniResim = new Bitmap(goruntu);

            _resim.Image?.Dispose();
            _resim.Image = yeniResim;
        }
        catch
        {
            if (!IsDisposed && istekNo == _fotoIstekNo)
                XtraMessageBox.Show("Fotoğraf görüntülenemedi.");
        }
    }
}
