using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace YurtDestek.Desktop;

public record OdaKaydi(
    int Id,
    string OdaNumarasi,
    string Blok,
    int Kat,
    int Kapasite,
    int KalanSayisi,
    int BosYatakSayisi,
    bool AktifMi,
    List<int>? DoluYatakNumaralari = null,
    int YatagiBelirsizOgrenciSayisi = 0)
{
    public string Duzenle => "Düzenle  ›";
    public string Gecmis => "Arıza geçmişi  ›";
    public string Gorunum => $"{Blok}-{OdaNumarasi}";
}

public record OgrenciKaydi(
    int Id,
    string Ad,
    string Soyad,
    string OgrenciNumarasi,
    string Telefon,
    int OdaId,
    string OdaNumarasi,
    string Blok,
    bool AktifMi,
    bool HesapEtkinMi,
    int? YatakNumarasi = null)
{
    public string Duzenle => "Düzenle  ›";
    public string Gecmis => "Arıza geçmişi  ›";
    public string TelefonMaskesi => YurtDestek.Core.Enums.RaporKurallari.TelefonMaskele(Telefon);
    public string YatakGorunum => YatakNumarasi?.ToString() ?? "Atanmamış";
}

public record PersonelKaydi(
    int Id,
    string Ad,
    string Soyad,
    string Telefon,
    string UzmanlikAlani,
    bool MusaitMi,
    bool AktifMi,
    List<int> KategoriIdleri,
    List<string> Kategoriler,
    int AktifGorevSayisi)
{
    public string KategorilerMetni =>
        string.Join(", ", Kategoriler);
}

public record YonetimCevabi(
    bool Basarili,
    string Mesaj);

public static class YonetimApiClient
{
    private static HttpRequestMessage IstekOlustur(
        OturumBilgisi oturum,
        HttpMethod metod,
        string adres,
        object? veri = null)
    {
        var istek = new HttpRequestMessage(metod, adres);

        istek.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer", oturum.Token);

        if (veri != null)
            istek.Content = JsonContent.Create(veri);

        return istek;
    }

    public static async Task<List<T>> ListeleAsync<T>(
        OturumBilgisi oturum, string adres)
    {
        using var istek = IstekOlustur(
            oturum, HttpMethod.Get, adres);

        using var cevap =
            await ApiClient.Http.SendAsync(istek);

        cevap.EnsureSuccessStatusCode();

        var ayarlar = new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web);
        ayarlar.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());

        return await cevap.Content
            .ReadFromJsonAsync<List<T>>(ayarlar)
            ?? new List<T>();
    }

    public static async Task IslemAsync(
        OturumBilgisi oturum,
        HttpMethod metod,
        string adres,
        object? veri = null)
    {
        using var istek = IstekOlustur(
            oturum, metod, adres, veri);

        using var cevap =
            await ApiClient.Http.SendAsync(istek);

        YonetimCevabi? sonuc = null;

        try
        {
            sonuc = await cevap.Content
                .ReadFromJsonAsync<YonetimCevabi>();
        }
        catch (System.Text.Json.JsonException)
        {
        }

        if (!cevap.IsSuccessStatusCode ||
            sonuc?.Basarili == false)
        {
            throw new InvalidOperationException(
                sonuc?.Mesaj ?? "İşlem gerçekleştirilemedi.");
        }
    }
}
