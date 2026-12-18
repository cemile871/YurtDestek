using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace YurtDestek.Desktop;

public record PersonelOneriKaydi(
    int Id,
    string AdSoyad,
    string UzmanlikAlani,
    int AktifGorevSayisi)
{
    public string Gorunum =>
        $"{AdSoyad} - {UzmanlikAlani} ({AktifGorevSayisi} görev)";
}

public record AyniOdaArizaKaydi(
    int ArizaId,
    string Baslik,
    string Aciklama,
    int OdaId,
    double BenzerlikYuzdesi);

public static class YoneticiArizaApiClient
{
    private static HttpRequestMessage IstekOlustur(
        OturumBilgisi oturum, HttpMethod metod,
        string adres, object? veri = null)
    {
        var istek = new HttpRequestMessage(metod, adres);

        istek.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", oturum.Token);

        if (veri != null)
            istek.Content = JsonContent.Create(veri);

        return istek;
    }

    private static async Task<T> GetirAsync<T>(
        OturumBilgisi oturum, string adres) where T : class
    {
        using var istek = IstekOlustur(
            oturum, HttpMethod.Get, adres);

        using var cevap = await ApiClient.Http.SendAsync(istek);

        cevap.EnsureSuccessStatusCode();

        return await cevap.Content.ReadFromJsonAsync<T>()
            ?? throw new InvalidOperationException(
                "Sunucudan cevap alınamadı.");
    }

    private static async Task GuncelleAsync(
        OturumBilgisi oturum, string adres, object veri)
    {
        using var istek = IstekOlustur(
            oturum, HttpMethod.Put, adres, veri);

        using var cevap = await ApiClient.Http.SendAsync(istek);

        cevap.EnsureSuccessStatusCode();
    }

    public static Task<List<PersonelOneriKaydi>> PersonelOnerileriAsync(
        OturumBilgisi oturum, int arizaId)
    {
        return GetirAsync<List<PersonelOneriKaydi>>(
            oturum,
            $"api/ariza-yonetim/{arizaId}/personel-oneri");
    }

    public static Task PersonelAtaAsync(
        OturumBilgisi oturum, int arizaId, int personelId)
    {
        return GuncelleAsync(
            oturum,
            $"api/ariza-yonetim/{arizaId}/personel-ata",
            new { personelId });
    }

    public static Task DurumDegistirAsync(
        OturumBilgisi oturum, int arizaId,
        int durum, string aciklama)
    {
        return GuncelleAsync(
            oturum,
            $"api/ariza-yonetim/{arizaId}/durum",
            new { durum, aciklama });
    }

    public static Task<List<AyniOdaArizaKaydi>> BenzerArizalarAsync(
        OturumBilgisi oturum, int arizaId)
    {
        return GetirAsync<List<AyniOdaArizaKaydi>>(
            oturum,
            $"api/yapay-zeka/ayni-oda/{arizaId}");
    }
}