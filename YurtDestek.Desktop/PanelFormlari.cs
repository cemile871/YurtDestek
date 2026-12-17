using DevExpress.XtraEditors;
using System.Drawing;
using System.Windows.Forms;

namespace YurtDestek.Desktop;

public class TemelPanelFormu : XtraForm
{
    protected TemelPanelFormu(
        OturumBilgisi oturum, string panelAdi)
    {
        Text = "YurtDestek | " + panelAdi;
        ClientSize = new Size(1000, 650);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.White;

        var ustPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 80,
            BackColor = Color.FromArgb(20, 46, 70)
        };

        var baslik = new Label
        {
            Text = "YurtDestek — " + panelAdi,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 20, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(20, 20)
        };

        var cikis = new SimpleButton
        {
            Text = "Çıkış yap",
            Dock = DockStyle.Right,
            Width = 110
        };

        cikis.Click += (_, _) =>
        {
            DialogResult = DialogResult.OK;
        };

        ustPanel.Controls.Add(baslik);
        ustPanel.Controls.Add(cikis);

        var karsilama = new Label
        {
            Text = "Hoş geldiniz, " + oturum.AdSoyad,
            Font = new Font("Segoe UI", 22, FontStyle.Bold),
            ForeColor = Color.FromArgb(20, 46, 70),
            AutoSize = true,
            Location = new Point(30, 120)
        };

        Controls.Add(karsilama);
        Controls.Add(ustPanel);
    }
}

public class OgrenciPanelFormu : TemelPanelFormu
{
    public OgrenciPanelFormu(OturumBilgisi oturum)
        : base(oturum, "Öğrenci paneli")
    {
    }
}

public class YoneticiPanelFormu : TemelPanelFormu
{
    public YoneticiPanelFormu(OturumBilgisi oturum)
        : base(oturum, "Yönetici paneli")
    {
    }
}