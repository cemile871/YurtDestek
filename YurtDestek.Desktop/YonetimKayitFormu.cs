using DevExpress.XtraEditors;
using System.Drawing;
using System.Windows.Forms;

namespace YurtDestek.Desktop;

public class YonetimKayitFormu : YurtFormu
{
    private readonly TableLayoutPanel _alanlar = new();
    private readonly SimpleButton _kaydet = new YdButon();

    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(
    System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Func<Task>? KaydetIslemi { get; set; } 

    public YonetimKayitFormu(string baslik)
    {
        Text = "YurtDestek | " + baslik;
        ClientSize = new Size(620, 620);
        MinimumSize = new Size(540, 480);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.White;

        var ana = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(20)
        };

        ana.RowStyles.Add(
            new RowStyle(SizeType.Absolute, 60));

        ana.RowStyles.Add(
            new RowStyle(SizeType.Percent, 100));

        ana.RowStyles.Add(
            new RowStyle(SizeType.Absolute, 60));

        ana.Controls.Add(new Label
        {
            Text = baslik,
            Font = new Font("Segoe UI", 22, FontStyle.Bold),
            ForeColor = Color.FromArgb(20, 46, 70),
            Dock = DockStyle.Fill
        }, 0, 0);

        _alanlar.Dock = DockStyle.Fill;
        _alanlar.ColumnCount = 1;
        _alanlar.AutoScroll = true;

        ana.Controls.Add(_alanlar, 0, 1);

        var butonlar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft
        };

        _kaydet.Text = "Kaydet";
        _kaydet.Size = new Size(150, 42);

        _kaydet.Click += async (_, _) =>
        {
            if (KaydetIslemi == null)
                return;

            _kaydet.Enabled = false;
            _alanlar.Enabled = false;

            try
            {
                await KaydetIslemi();

                XtraMessageBox.Show(
                    "İşlem başarıyla tamamlandı.");

                DialogResult = DialogResult.OK;
            }
            catch (InvalidOperationException ex)
            {
                XtraMessageBox.Show(ex.Message);
            }
            catch
            {
                XtraMessageBox.Show(
                    "İşlem sırasında hata oluştu.");
            }
            finally
            {
                if (!IsDisposed)
                {
                    _kaydet.Enabled = true;
                    _alanlar.Enabled = true;
                }
            }
        };

        var vazgec = new YdButon
        {
            Text = "Vazgeç",
            Size = new Size(110, 42),
            DialogResult = DialogResult.Cancel
        };

        butonlar.Controls.Add(_kaydet);
        butonlar.Controls.Add(vazgec);

        ana.Controls.Add(butonlar, 0, 2);

        Controls.Add(ana);
    }

    private void SatirEkle(Control kontrol, int yukseklik)
    {
        int satir = _alanlar.RowCount++;

        _alanlar.RowStyles.Add(
            new RowStyle(SizeType.Absolute, yukseklik));

        kontrol.Dock = DockStyle.Fill;

        _alanlar.Controls.Add(kontrol, 0, satir);
    }

    public void AlanEkle(
        string baslik, Control kontrol, int yukseklik = 42)
    {
        var etiket = new Label
        {
            Text = baslik,
            Font = new Font("Segoe UI", 11, FontStyle.Bold),
            ForeColor = Color.FromArgb(20, 46, 70)
        };

        SatirEkle(etiket, 28);
        SatirEkle(kontrol, yukseklik);
    }

    public TextEdit MetinEkle(
        string baslik,
        string deger = "",
        bool saltOkunur = false)
    {
        var alan = new TextEdit
        {
            Text = deger
        };

        alan.Properties.AutoHeight = false;
        alan.Properties.ReadOnly = saltOkunur;

        AlanEkle(baslik, alan);

        return alan;
    }

    public static string ZorunluMetin(
        TextEdit alan, string baslik)
    {
        string deger = alan.Text.Trim();

        if (string.IsNullOrWhiteSpace(deger))
            throw new InvalidOperationException(
                baslik + " boş bırakılamaz.");

        return deger;
    }

    public static int TamSayi(
        TextEdit alan, string baslik)
    {
        if (!int.TryParse(alan.Text.Trim(), out int deger))
            throw new InvalidOperationException(
                baslik + " tam sayı olmalıdır.");

        return deger;
    }
}
