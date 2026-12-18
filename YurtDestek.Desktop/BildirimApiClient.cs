using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace YurtDestek.Desktop;

public record BildirimKaydi(
    int Id,
    int? ArizaId,
    string Baslik,
    string Mesaj,
    bool OkunduMu,
    DateTime Tarih)
{
    public string Gorunum =>
        $"{(OkunduMu ? "✓" : "●")} {Baslik}";
}

public static class BildirimApiClient
{
    private static HttpRequestMessage IstekOlustur(
        OturumBilgisi oturum, HttpMethod metod, string adres)
    {
        var istek = new HttpRequestMessage(metod, adres);

        istek.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", oturum.Token);

        return istek;
    }

    public static async Task<List<BildirimKaydi>> ListeleAsync(
        OturumBilgisi oturum)
    {
        using var istek = IstekOlustur(
            oturum, HttpMethod.Get, "api/bildirim");

        using var cevap = await ApiClient.Http.SendAsync(istek);

        cevap.EnsureSuccessStatusCode();

        return await cevap.Content
            .ReadFromJsonAsync<List<BildirimKaydi>>()
            ?? new List<BildirimKaydi>();
    }

    public static async Task OkunduAsync(
        OturumBilgisi oturum, int id)
    {
        using var istek = IstekOlustur(
            oturum, HttpMethod.Put,
            $"api/bildirim/{id}/okundu");

        using var cevap = await ApiClient.Http.SendAsync(istek);

        cevap.EnsureSuccessStatusCode();
    }

    public static async Task TumunuOkuAsync(
        OturumBilgisi oturum)
    {
        using var istek = IstekOlustur(
            oturum, HttpMethod.Put,
            "api/bildirim/tumunu-oku");

        using var cevap = await ApiClient.Http.SendAsync(istek);

        cevap.EnsureSuccessStatusCode();
    }
}