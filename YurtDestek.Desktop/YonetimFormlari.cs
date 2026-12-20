using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using System.Drawing;
using System.Net.Http;
using System.Windows.Forms;

namespace YurtDestek.Desktop;

public class YonetimListesiFormu<T> : YurtFormu where T : class
{
    protected readonly OturumBilgisi Oturum;

    private readonly Func<Task<List<T>>> _listele;
    private readonly GridControl _grid = new();
    private readonly GridView _view;
    private readonly FlowLayoutPanel _butonlar = new();
    private readonly TableLayoutPanel _govde = new();
    private List<T> _tumKayitlar = new();
    private readonly System.Windows.Forms.ComboBox _blokFiltre = new() { Width = 165, DropDownStyle = ComboBoxStyle.DropDownList };
    private Func<T, string>? _blokSec;
    private Func<T, string>? _aramaSec;
    private readonly TextEdit _arama = new() { Width = 215 };
    private readonly Label _sayfaBilgisi = new() { AutoSize = false, Width = 210, Height = 42, TextAlign = ContentAlignment.MiddleLeft };
    private readonly SimpleButton _onceki = new() { Text = "‹ Önceki", Width = 100, Height = 40 };
    private readonly SimpleButton _sonraki = new() { Text = "Sonraki ›", Width = 100, Height = 40 };
    private int _sayfa;

    protected YonetimListesiFormu(
        OturumBilgisi oturum,
        string baslik,
        Func<Task<List<T>>> listele)
    {
        Oturum = oturum;
        _listele = listele;

        Text = "YurtDestek | " + baslik;
        ClientSize = new Size(1100, 650);
        MinimumSize = new Size(800, 500);
        StartPosition = FormStartPosition.CenterParent;

        _govde.Dock = DockStyle.Fill;
        _govde.ColumnCount = 1;
        _govde.RowCount = 3;
        _govde.Padding = new Padding(20);
        _govde.BackColor = Color.FromArgb(240, 244, 248);

        _govde.RowStyles.Add(
            new RowStyle(SizeType.Absolute, 65));

        _govde.RowStyles.Add(
            new RowStyle(SizeType.Absolute, 100));

        _govde.RowStyles.Add(
            new RowStyle(SizeType.Percent, 100));

        var etiket = new Label
        {
            Text = baslik,
            Font = new Font("Segoe UI", 23, FontStyle.Bold),
            ForeColor = Color.FromArgb(20, 46, 70),
            Dock = DockStyle.Fill
        };

        _govde.Controls.Add(etiket, 0, 0);

        _butonlar.Dock = DockStyle.Fill;
        _butonlar.AutoScroll = true;

        _govde.Controls.Add(_butonlar, 0, 1);

        _view = new GridView(_grid);

        _grid.MainView = _view;
        _grid.Dock = DockStyle.Fill;

        _view.OptionsBehavior.Editable = false;
        _view.OptionsView.ShowGroupPanel = false;
        _view.OptionsView.ShowAutoFilterRow = true;
        _view.OptionsView.ColumnAutoWidth = false;

        _govde.Controls.Add(_grid, 0, 2);

        Controls.Add(_govde);

        ButonEkle("Yenile", YenileAsync);

        Shown += async (_, _) =>
        {
            YurtTablo.Uyarla(_grid, _view, _aramaSec == null);
            await CalistirAsync(YenileAsync);
        };
    }

    protected void BlokFiltresiEkle(Func<T, string> sec, Func<T, string> aramaSec)
    {
        _blokSec = sec; _aramaSec = aramaSec;
        _view.OptionsCustomization.AllowSort = false;
        _arama.Properties.NullValuePrompt = "Ad, numara, oda ara";
        _arama.Properties.AutoHeight = false; _arama.Height = 38;
        _arama.EditValueChanged += (_, _) => { _sayfa = 0; KayitlariGoster(); };
        _blokFiltre.Items.Add("Tüm bloklar");
        _blokFiltre.SelectedIndex = 0;
        _blokFiltre.SelectedIndexChanged += (_, _) => { _sayfa = 0; KayitlariGoster(); };
        _butonlar.Controls.Add(_blokFiltre);
        _butonlar.Controls.Add(_arama);
        _govde.RowCount = 4;
        _govde.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        var alt = new FlowLayoutPanel { Dock = DockStyle.Fill };
        _onceki.Click += (_, _) => { if (_sayfa > 0) _sayfa--; KayitlariGoster(); };
        _sonraki.Click += (_, _) => { _sayfa++; KayitlariGoster(); };
        alt.Controls.Add(_sayfaBilgisi); alt.Controls.Add(_onceki); alt.Controls.Add(_sonraki);
        _govde.Controls.Add(alt, 0, 3);
    }
    private void KayitlariGoster()
    {
        if (IsDisposed) return;
        if (_aramaSec == null) { _grid.DataSource = _tumKayitlar; return; }
        IEnumerable<T> q = _tumKayitlar;
        if (_blokSec != null && _blokFiltre.SelectedIndex > 0) q = q.Where(x => _blokSec(x) == _blokFiltre.Text);
        string metin = _arama.Text.Trim();
        if (metin.Length > 0) q = q.Where(x => _aramaSec(x).Contains(metin, StringComparison.CurrentCultureIgnoreCase));
        var liste = q.ToList();
        int sayfaAdet = Math.Max(1, (liste.Count + 49) / 50);
        _sayfa = Math.Clamp(_sayfa, 0, sayfaAdet - 1);
        _grid.DataSource = liste.Skip(_sayfa * 50).Take(50).ToList();
        _sayfaBilgisi.Text = $"Sayfa {_sayfa+1}/{sayfaAdet} · {liste.Count} kayıt";
        _onceki.Enabled = _sayfa > 0; _sonraki.Enabled = _sayfa + 1 < sayfaAdet;
    }

    protected void SutunEkle(
        string alan, string baslik, int genislik)
    {
        _view.Columns.AddVisible(alan, baslik)
            .Width = genislik;
    }

    protected T SeciliKayit()
    {
        if (_view.GetFocusedRow() is not T kayit)
            throw new InvalidOperationException(
                "Lütfen bir kayıt seçin.");

        return kayit;
    }

    protected void ButonEkle(
        string metin, Func<Task> islem)
    {
        var buton = new SimpleButton
        {
            Text = metin,
            Size = new Size(145, 42)
        };

        buton.Click += async (_, _) =>
            await CalistirAsync(islem);

        _butonlar.Controls.Add(buton);
    }

    internal override async void SayfaYenidenAcildi()
    {
        if (_govde.Enabled) await CalistirAsync(YenileAsync);
    }

    private async Task CalistirAsync(Func<Task> islem)
    {
        _govde.Enabled = false;

        try
        {
            await islem();
        }
        catch (InvalidOperationException ex)
        {
            XtraMessageBox.Show(ex.Message);
        }
        catch
        {
            XtraMessageBox.Show(
                "İşlem gerçekleştirilemedi. Bağlantıyı kontrol edin.");
        }
        finally
        {
            if (!IsDisposed)
                _govde.Enabled = true;
        }
    }

    protected async Task YenileAsync()
    {
        var kayitlar = await _listele();

        if (!IsDisposed)
        {
            _tumKayitlar = kayitlar;
            if (_blokSec != null)
            {
                var once = _blokFiltre.Text;
                _blokFiltre.Items.Clear();
                _blokFiltre.Items.Add("Tüm bloklar");
                _blokFiltre.Items.AddRange(kayitlar.Select(_blokSec).Distinct().OrderBy(x => x).Cast<object>().ToArray());
                _blokFiltre.SelectedIndex = _blokFiltre.Items.Contains(once) ? _blokFiltre.Items.IndexOf(once) : 0;
            }
            KayitlariGoster();
        }
    }

    protected bool OnayAl(string mesaj)
    {
        return XtraMessageBox.Show(
            mesaj,
            "İşlem onayı",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question)
            == DialogResult.Yes;
    }
}

// ==================== ODA YÖNETİMİ ====================

public class OdaYonetimFormu : YonetimListesiFormu<OdaKaydi>
{
    public OdaYonetimFormu(OturumBilgisi oturum)
        : base(oturum, "Oda yönetimi",
            () => YonetimApiClient.ListeleAsync<OdaKaydi>(
                oturum, "api/oda"))
    {
        SutunEkle("Id", "No", 55);
        SutunEkle("Blok", "Blok", 90);
        SutunEkle("OdaNumarasi", "Oda", 100);
        SutunEkle("Kat", "Kat", 70);
        SutunEkle("Kapasite", "Kapasite", 100);
        SutunEkle("KalanSayisi", "Kalan öğrenci", 120);
        SutunEkle("BosYatakSayisi", "Boş yatak", 110);
        SutunEkle("AktifMi", "Aktif", 90);

        ButonEkle("Yeni oda", () => DuzenleAsync(null));

        ButonEkle("Düzenle", () =>
            DuzenleAsync(SeciliKayit()));

        ButonEkle("Aktif / pasif yap", AktiflikAsync);
    }

    private async Task DuzenleAsync(OdaKaydi? mevcut)
    {
        using var form = new YonetimKayitFormu(
            mevcut == null ? "Yeni oda" : "Odayı düzenle");

        var blok = form.MetinEkle(
            "Blok", mevcut?.Blok ?? "");

        var numara = form.MetinEkle(
            "Oda numarası", mevcut?.OdaNumarasi ?? "");

        var kat = form.MetinEkle(
            "Kat", mevcut?.Kat.ToString() ?? "1");

        var kapasite = form.MetinEkle(
            "Kapasite", mevcut?.Kapasite.ToString() ?? "4");

        form.KaydetIslemi = async () =>
        {
            var veri = new
            {
                odaNumarasi = YonetimKayitFormu.ZorunluMetin(
                    numara, "Oda numarası"),

                blok = YonetimKayitFormu.ZorunluMetin(
                    blok, "Blok"),

                kat = YonetimKayitFormu.TamSayi(kat, "Kat"),

                kapasite = YonetimKayitFormu.TamSayi(
                    kapasite, "Kapasite")
            };

            if (veri.kapasite <= 0)
                throw new InvalidOperationException(
                    "Kapasite sıfırdan büyük olmalıdır.");

            await YonetimApiClient.IslemAsync(
                Oturum,
                mevcut == null ? HttpMethod.Post : HttpMethod.Put,
                mevcut == null
                    ? "api/oda"
                    : $"api/oda/{mevcut.Id}",
                veri);
        };

        if (form.ShowDialog(this) == DialogResult.OK)
            await YenileAsync();
    }

    private async Task AktiflikAsync()
    {
        var oda = SeciliKayit();

        if (!OnayAl(oda.AktifMi
            ? "Odayı pasifleştirmek istiyor musunuz?"
            : "Odayı etkinleştirmek istiyor musunuz?"))
        {
            return;
        }

        await YonetimApiClient.IslemAsync(
            Oturum,
            oda.AktifMi ? HttpMethod.Delete : HttpMethod.Put,
            oda.AktifMi
                ? $"api/oda/{oda.Id}"
                : $"api/oda/{oda.Id}/aktiflestir");

        await YenileAsync();
    }
}

// ==================== ÖĞRENCİ YÖNETİMİ ====================

public class OgrenciYonetimFormu :
    YonetimListesiFormu<OgrenciKaydi>
{
    public OgrenciYonetimFormu(OturumBilgisi oturum, bool kayitYonetimi = false)
        : base(oturum, kayitYonetimi ? "Öğrenci kayıt yönetimi" : "Öğrenciler",
            async () => (await YonetimApiClient.ListeleAsync<OgrenciKaydi>(
                oturum, "api/ogrenci")).Where(x => kayitYonetimi || x.AktifMi).OrderBy(x => x.Blok).ThenBy(x => x.OdaNumarasi).ThenBy(x => x.OgrenciNumarasi).ToList())
    {
        SutunEkle("OgrenciNumarasi", "Öğrenci no", 120);
        SutunEkle("Ad", "Ad", 125);
        SutunEkle("Soyad", "Soyad", 125);
        SutunEkle("Telefon", "Telefon", 145);
        SutunEkle("Blok", "Blok", 70);
        SutunEkle("OdaNumarasi", "Oda", 80);
        SutunEkle("YatakGorunum", "Yatak no", 105);
        if (kayitYonetimi)
        {
            SutunEkle("AktifMi", "Aktif", 80);
            SutunEkle("HesapEtkinMi", "Hesap etkin", 110);
            ButonEkle("Yeni öğrenci", () => DuzenleAsync(null));
        }
        BlokFiltresiEkle(x => x.Blok, x => $"{x.OgrenciNumarasi} {x.Ad} {x.Soyad} {x.Blok}-{x.OdaNumarasi}");

        ButonEkle("Düzenle", () =>
            DuzenleAsync(SeciliKayit()));

        if (kayitYonetimi) ButonEkle("Pasifleştir", PasiflestirAsync);
    }

    private async Task DuzenleAsync(OgrenciKaydi? mevcut)
    {
        if (mevcut != null && !mevcut.AktifMi)
            throw new InvalidOperationException(
                "Bu öğrenci kaydı pasiftir.");

        var odalar =
            await YonetimApiClient.ListeleAsync<OdaKaydi>(
                Oturum, "api/oda");

        odalar = odalar.Where(x =>
            x.AktifMi &&
            ((x.BosYatakSayisi > 0 && x.YatagiBelirsizOgrenciSayisi == 0) ||
             x.Id == mevcut?.OdaId)).ToList();

        using var form = new YonetimKayitFormu(
            mevcut == null
                ? "Yeni öğrenci kaydı"
                : "Öğrenciyi düzenle");

        var ad = form.MetinEkle(
            "Ad", mevcut?.Ad ?? "");

        var soyad = form.MetinEkle(
            "Soyad", mevcut?.Soyad ?? "");

        var numara = form.MetinEkle(
            "Öğrenci numarası",
            mevcut?.OgrenciNumarasi ?? "",
            mevcut != null);

        var telefon = form.MetinEkle(
            "Telefon",
            mevcut?.Telefon ?? "",
            mevcut != null);

        var oda = new System.Windows.Forms.ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            DisplayMember = "Gorunum",
            ValueMember = "Id",
            DataSource = odalar
        };

        if (mevcut != null)
            oda.SelectedValue = mevcut.OdaId;
        else
            oda.SelectedIndex = -1;

        form.AlanEkle("Kalacağı oda", oda);
        var yatak = new System.Windows.Forms.ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        void YataklariGoster()
        {
            yatak.Items.Clear();
            if (oda.SelectedItem is not OdaKaydi sec) return;
            var dolu = sec.DoluYatakNumaralari ?? new List<int>();
            foreach (int n in Enumerable.Range(1, sec.Kapasite))
                if (!dolu.Contains(n) || (mevcut?.OdaId == sec.Id && mevcut.YatakNumarasi == n))
                    yatak.Items.Add(n);
            if (mevcut?.OdaId == sec.Id && mevcut.YatakNumarasi.HasValue)
                yatak.SelectedItem = mevcut.YatakNumarasi.Value;
            else yatak.SelectedIndex = -1;
        }
        oda.SelectedIndexChanged += (_, _) => YataklariGoster();
        YataklariGoster();
        form.AlanEkle("Yatak numarası", yatak);
        if (mevcut != null && mevcut.YatakNumarasi == null)
            form.AlanEkle("Eski kayıt", new Label { Text = "Gerçek yatak numarasını doğrulayarak seçin.", AutoSize = false }, 38);
        if (odalar.Count == 0)
            form.AlanEkle("Yerleşim", new Label { Text = "Uygun oda yok. Eski yatak atamalarını kontrol edin.", AutoSize = false }, 48);

        form.KaydetIslemi = async () =>
        {
            if (oda.SelectedItem is not OdaKaydi secilen)
                throw new InvalidOperationException(
                    "Lütfen bir oda seçin.");

            if (yatak.SelectedItem is not int yatakNo)
                throw new InvalidOperationException("Lütfen bir yatak numarası seçin.");

            string ogrenciAd =
                YonetimKayitFormu.ZorunluMetin(ad, "Ad");

            string ogrenciSoyad =
                YonetimKayitFormu.ZorunluMetin(soyad, "Soyad");

            if (mevcut == null)
            {
                await YonetimApiClient.IslemAsync(
                    Oturum,
                    HttpMethod.Post,
                    "api/hesap/ogrenci-kaydet",
                    new
                    {
                        ad = ogrenciAd,
                        soyad = ogrenciSoyad,

                        ogrenciNumarasi =
                            YonetimKayitFormu.ZorunluMetin(
                                numara, "Öğrenci numarası"),

                        telefon =
                            YonetimKayitFormu.ZorunluMetin(
                                telefon, "Telefon"),

                        odaId = secilen.Id,
                        yatakNumarasi = yatakNo
                    });
            }
            else
            {
                await YonetimApiClient.IslemAsync(
                    Oturum,
                    HttpMethod.Put,
                    $"api/ogrenci/{mevcut.Id}",
                    new
                    {
                        ad = ogrenciAd,
                        soyad = ogrenciSoyad,
                        odaId = secilen.Id,
                        yatakNumarasi = yatakNo
                    });
            }
        };

        if (form.ShowDialog(this) == DialogResult.OK)
            await YenileAsync();
    }

    private async Task PasiflestirAsync()
    {
        var ogrenci = SeciliKayit();

        if (!ogrenci.AktifMi)
            return;

        if (!OnayAl(
            "Öğrenciyi pasifleştirmek istiyor musunuz? " +
            "Öğrenci artık sisteme giriş yapamayacaktır."))
        {
            return;
        }

        await YonetimApiClient.IslemAsync(
            Oturum,
            HttpMethod.Delete,
            $"api/ogrenci/{ogrenci.Id}");

        await YenileAsync();
    }
}

// ==================== PERSONEL YÖNETİMİ ====================

public class PersonelYonetimFormu :
    YonetimListesiFormu<PersonelKaydi>
{
    public PersonelYonetimFormu(OturumBilgisi oturum)
        : base(oturum, "Teknik personel yönetimi",
            () => YonetimApiClient.ListeleAsync<PersonelKaydi>(
                oturum, "api/personel"))
    {
        SutunEkle("Ad", "Ad", 120);
        SutunEkle("Soyad", "Soyad", 120);
        SutunEkle("Telefon", "Telefon", 140);
        SutunEkle("UzmanlikAlani", "Uzmanlık", 155);
        SutunEkle("KategorilerMetni", "Kategoriler", 180);
        SutunEkle("MusaitMi", "Müsait", 85);
        SutunEkle("AktifMi", "Aktif", 80);
        SutunEkle("AktifGorevSayisi", "Aktif görev", 110);

        ButonEkle("Yeni personel", () => DuzenleAsync(null));

        ButonEkle("Düzenle", () =>
            DuzenleAsync(SeciliKayit()));

        ButonEkle("Müsaitlik değiştir", MusaitlikAsync);

        ButonEkle("Aktif / pasif yap", AktiflikAsync);
    }

    private async Task DuzenleAsync(PersonelKaydi? mevcut)
    {
        var kategoriler =
            await ArizaBildirimApiClient.KategorilerAsync(Oturum);

        using var form = new YonetimKayitFormu(
            mevcut == null
                ? "Yeni teknik personel"
                : "Personeli düzenle");

        var ad = form.MetinEkle(
            "Ad", mevcut?.Ad ?? "");

        var soyad = form.MetinEkle(
            "Soyad", mevcut?.Soyad ?? "");

        var telefon = form.MetinEkle(
            "Telefon", mevcut?.Telefon ?? "");

        var uzmanlik = form.MetinEkle(
            "Uzmanlık alanı", mevcut?.UzmanlikAlani ?? "");

        var kategoriListesi =
            new System.Windows.Forms.CheckedListBox
            {
                CheckOnClick = true,
                DisplayMember = "Ad"
            };

        foreach (var kategori in kategoriler)
        {
            kategoriListesi.Items.Add(
                kategori,
                mevcut?.KategoriIdleri.Contains(kategori.Id)
                    == true);
        }

        form.AlanEkle(
            "İlgilenebileceği arıza kategorileri",
            kategoriListesi, 150);

        var musait = new System.Windows.Forms.CheckBox
        {
            Text = "Görev almaya müsait",
            Checked = mevcut?.MusaitMi ?? true
        };

        form.AlanEkle("Müsaitlik", musait, 35);

        form.KaydetIslemi = async () =>
        {
            var kategoriIdleri = kategoriListesi
                .CheckedItems
                .Cast<KategoriSecenek>()
                .Select(x => x.Id)
                .ToList();

            if (kategoriIdleri.Count == 0)
                throw new InvalidOperationException(
                    "En az bir arıza kategorisi seçin.");

            var veri = new
            {
                ad = YonetimKayitFormu.ZorunluMetin(ad, "Ad"),

                soyad = YonetimKayitFormu.ZorunluMetin(
                    soyad, "Soyad"),

                telefon = YonetimKayitFormu.ZorunluMetin(
                    telefon, "Telefon"),

                uzmanlikAlani =
                    YonetimKayitFormu.ZorunluMetin(
                        uzmanlik, "Uzmanlık alanı"),

                kategoriIdleri,

                musaitMi = musait.Checked
            };

            await YonetimApiClient.IslemAsync(
                Oturum,
                mevcut == null ? HttpMethod.Post : HttpMethod.Put,
                mevcut == null
                    ? "api/personel"
                    : $"api/personel/{mevcut.Id}",
                veri);
        };

        if (form.ShowDialog(this) == DialogResult.OK)
            await YenileAsync();
    }

    private async Task MusaitlikAsync()
    {
        var personel = SeciliKayit();

        await YonetimApiClient.IslemAsync(
            Oturum,
            HttpMethod.Put,
            $"api/personel/{personel.Id}/musaitlik",
            new { musaitMi = !personel.MusaitMi });

        await YenileAsync();
    }

    private async Task AktiflikAsync()
    {
        var personel = SeciliKayit();

        if (!OnayAl(personel.AktifMi
            ? "Personeli pasifleştirmek istiyor musunuz?"
            : "Personeli etkinleştirmek istiyor musunuz?"))
        {
            return;
        }

        await YonetimApiClient.IslemAsync(
            Oturum,
            personel.AktifMi
                ? HttpMethod.Delete
                : HttpMethod.Put,
            personel.AktifMi
                ? $"api/personel/{personel.Id}"
                : $"api/personel/{personel.Id}/aktiflestir");

        await YenileAsync();
    }
}
