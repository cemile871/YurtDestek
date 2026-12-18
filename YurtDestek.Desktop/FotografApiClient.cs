using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace YurtDestek.Desktop;

public record FotografKayitCevabi(
    bool Basarili,
    string Mesaj,
    int? FotografId);

public static class FotografApiClient
{
    public static async Task<FotografKayitCevabi> YukleAsync(
        OturumBilgisi oturum,
        int arizaId,
        string dosyaYolu)
    {
        using var akis = File.OpenRead(dosyaYolu);

        using var icerik = new StreamContent(akis);

        string uzanti = Path.GetExtension(dosyaYolu)
            .ToLowerInvariant();

        icerik.Headers.ContentType =
            new MediaTypeHeaderValue(
                uzanti == ".png" ? "image/png" : "image/jpeg");

        using var form = new MultipartFormDataContent();

        form.Add(
            icerik,
            "dosya",
            Path.GetFileName(dosyaYolu));

        using var istek = new HttpRequestMessage(
            HttpMethod.Post, $"api/fotograf/{arizaId}");

        istek.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer", oturum.Token);

        istek.Content = form;

        using var cevap = await ApiClient.Http.SendAsync(istek);

        cevap.EnsureSuccessStatusCode();

        return await cevap.Content
            .ReadFromJsonAsync<FotografKayitCevabi>()
            ?? throw new InvalidOperationException(
                "Fotoğraf yükleme cevabı alınamadı.");
    }
}