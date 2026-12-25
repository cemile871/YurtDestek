namespace YurtDestek.Desktop;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        YurtTema.Baslat();

        while (true)
        {
            using var giris = new GirisFormu();

            if (giris.ShowDialog() != DialogResult.OK ||
                giris.Oturum == null)
            {
                break;
            }

            var oturum = giris.Oturum;

            using Form panel = oturum.Rol=="Personel" ? new TeknikPanel(oturum) : oturum.Rol == "Yonetici"
                ? new YoneticiPanelFormu(oturum)
                : new OgrenciPanelFormu(oturum);

            if (panel.ShowDialog() != DialogResult.OK)
                break;
        }
    }
}
