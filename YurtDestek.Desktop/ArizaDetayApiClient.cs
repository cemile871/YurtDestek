using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace YurtDestek.Desktop;

public record FotografListeKaydi(
    int Id,
    string DosyaAdi,
    long DosyaBoyutu);

public static class ArizaDetayApiClient
{
    private static HttpRequestMessage IstekOlustur(
        OturumBilgisi oturum, string adres)
    {
        var istek = new HttpRequestMessage(HttpMethod.Get, adres);

        istek.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer", oturum.Token);

        return istek;
    }

    private static async Task<T> GetirAsync<T>(
        OturumBilgisi oturum, string adres) where T : class
    {
        using var istek = IstekOlustur(oturum, adres);
        using var cevap = await ApiClient.Http.SendAsync(istek);

        cevap.EnsureSuccessStatusCode();

        var ayarlar = new JsonSerializerOptions(
            JsonSerializerDefaults.Web);

        ayarlar.Converters.Add(new JsonStringEnumConverter());

        return await cevap.Content.ReadFromJsonAsync<T>(ayarlar)
            ?? throw new InvalidOperationException(
                "Sunucudan geçerli cevap alınamadı.");
    }

    public static Task<ArizaApiKaydi> ArizaGetirAsync(
        OturumBilgisi oturum, int arizaId)
    {
        return GetirAsync<ArizaApiKaydi>(
            oturum, $"api/ariza/{arizaId}");
    }

    public static Task<List<FotografListeKaydi>> FotograflariGetirAsync(
        OturumBilgisi oturum, int arizaId)
    {
        return GetirAsync<List<FotografListeKaydi>>(
            oturum, $"api/fotograf/ariza/{arizaId}");
    }

    public static async Task<byte[]> FotografGetirAsync(
        OturumBilgisi oturum, int fotografId)
    {
        using var istek = IstekOlustur(
            oturum, $"api/fotograf/{fotografId}");

        using var cevap = await ApiClient.Http.SendAsync(istek);

        cevap.EnsureSuccessStatusCode();

        return await cevap.Content.ReadAsByteArrayAsync();
    }
}