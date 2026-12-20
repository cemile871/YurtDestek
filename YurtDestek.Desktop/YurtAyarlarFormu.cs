using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using DevExpress.XtraEditors;
using System.Drawing;
using System.Windows.Forms;

namespace YurtDestek.Desktop;

internal sealed class YurtAyarlarFormu : YurtFormu
{
    internal YurtAyarlarFormu(OturumBilgisi oturum, bool yonetici)
    {
        Text = "Ayarlar";
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(24), AutoScroll = true };
        foreach (int n in new[] { 64, 100, 100, 100, 100 }) root.RowStyles.Add(new RowStyle(SizeType.Absolute, n));
        Controls.Add(root);
        root.Controls.Add(YurtTema.Baslik("Ayarlar", 23), 0, 0);
        void Kart(int satir, string baslik, string aciklama, SimpleButton b)
        {
            var p = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Tag = YurtTema.Kart, Padding = new Padding(14), Margin = new Padding(4) };
            p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); p.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 200));
            p.RowStyles.Add(new RowStyle(SizeType.Percent, 50)); p.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            p.Controls.Add(YurtTema.Baslik(baslik, 13), 0, 0); p.Controls.Add(YurtTema.Baslik(aciklama, 11, true), 0, 1);
            b.Dock = DockStyle.Fill; p.Controls.Add(b, 1, 0); p.SetRowSpan(b, 2);
            root.Controls.Add(p, 0, satir);
        }
        Kart(1, "Görünüm", "Açık veya koyu temayı seçin.", YurtTema.TemaButonu());
        var yenile = new SimpleButton { Text = YurtTema.OtomatikYenile ? "Otomatik: açık" : "Otomatik: kapalı" };
        yenile.Click += (_, _) =>
        {
            YurtTema.OtomatikYenileDegistir(!YurtTema.OtomatikYenile);
            yenile.Text = YurtTema.OtomatikYenile ? "Otomatik: açık" : "Otomatik: kapalı";
        };
        Kart(4, "Otomatik yenileme", "Arıza listesi ve bildirim sayısı 45 saniyede bir güncellenir.", yenile);
        if (yonetici)
        {
            var oda = new SimpleButton { Text = "Oda ayarları" };
            oda.Click += (_, _) => { using var f = new OdaYonetimFormu(oturum); f.ShowDialog(this); };
            Kart(2, "Oda yönetimi", "İlk kurulum, oda tanımlama ve kapasite düzenleme.", oda);
            var ogrenci = new SimpleButton { Text = "Kayıt yönetimi" };
            ogrenci.Click += (_, _) => { using var f = new OgrenciYonetimFormu(oturum, true); f.ShowDialog(this); };
            Kart(3, "Öğrenci kayıt işlemleri", "Yeni kayıt ve ayrılan öğrencinin hesabını kapatma.", ogrenci);
        }
        else
        {
            var sifre = new SimpleButton { Text = "Şifreyi değiştir" };
            sifre.Click += (_, _) => { using var f = new HesapKurtarmaFormu(false); f.ShowDialog(this); };
            Kart(2, "Hesap güvenliği", "Kayıtlı telefonunuza doğrulama kodu isteyerek şifrenizi yenileyin.", sifre);
        }
    }
}

internal sealed class YurtProfilFormu : YurtFormu
{
    public record ProfilKimlik(string KullaniciAdi, string? OgrenciNumarasi, string? Blok, string? OdaNumarasi, int? YatakNumarasi);
    internal YurtProfilFormu(OturumBilgisi oturum)
    {
        Text = "Profilim";
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(24) };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 65));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 125));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(root);
        root.Controls.Add(YurtTema.Baslik("Profilim", 23), 0, 0);
        var ad = new Label();
        root.Controls.Add(YurtTema.OzetKart("Ad soyad", ad, Color.DarkBlue), 0, 1);
        ad.Font = new Font("Segoe UI", 20, FontStyle.Bold); ad.Text = oturum.AdSoyad;
        var bilgiler = YurtTema.Baslik("Öğrenci numarası yükleniyor...", 13, true);
        root.Controls.Add(bilgiler, 0, 2);
        Shown += async (_, _) =>
        {
            try
            {
                using var istek = new HttpRequestMessage(HttpMethod.Get, "api/hesap/ben");
                istek.Headers.Authorization = new AuthenticationHeaderValue("Bearer", oturum.Token);
                using var cevap = await ApiClient.Http.SendAsync(istek);
                cevap.EnsureSuccessStatusCode();
                var profil = await cevap.Content.ReadFromJsonAsync<ProfilKimlik>();
                if (!IsDisposed) bilgiler.Text = profil == null ? "Öğrenci bilgisi alınamadı." :
                    $"Öğrenci numarası: {profil.OgrenciNumarasi ?? profil.KullaniciAdi}\n\n" +
                    $"Oda: {profil.Blok}-{profil.OdaNumarasi}\n\n" +
                    $"Yatak numarası: {profil.YatakNumarasi?.ToString() ?? "Atanmamış"}";
            }
            catch { if (!IsDisposed) bilgiler.Text = "Öğrenci bilgisi alınamadı."; }
        };
    }
}
