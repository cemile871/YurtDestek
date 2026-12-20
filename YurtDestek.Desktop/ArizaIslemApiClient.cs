using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace YurtDestek.Desktop;

public static class ArizaIslemApiClient
{
    private static async Task IslemAsync(
        OturumBilgisi oturum,
        HttpMethod metod,
        string adres,
        object? veri = null)
    {
        using var istek = new HttpRequestMessage(metod, adres);

        istek.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", oturum.Token);

        if (veri != null)
            istek.Content = JsonContent.Create(veri);

        using var cevap = await ApiClient.Http.SendAsync(istek);

        if (!cevap.IsSuccessStatusCode)
        {
            string mesaj = "İşlem gerçekleştirilemedi.";

            if (cevap.StatusCode ==
                System.Net.HttpStatusCode.Unauthorized)
            {
                mesaj = "Oturum süreniz dolmuş. Tekrar giriş yapın.";
            }
            else
            {
                try
                {
                    using var json = JsonDocument.Parse(
                        await cevap.Content.ReadAsStringAsync());

                    if (json.RootElement.TryGetProperty(
                        "mesaj", out var alan))
                    {
                        mesaj = alan.GetString() ?? mesaj;
                    }
                }
                catch
                {
                    // Sunucunun genel hata mesajı kullanılır.
                }
            }

            throw new InvalidOperationException(mesaj);
        }
    }

    public static Task GuncelleAsync(
        OturumBilgisi oturum, int id,
        string baslik, string aciklama,
        int kategoriId, int oncelik)
    {
        return IslemAsync(
            oturum, HttpMethod.Put,
            $"api/ariza/{id}",
            new { baslik, aciklama, kategoriId, oncelik });
    }

    public static Task SilAsync(
        OturumBilgisi oturum, int id)
    {
        return IslemAsync(
            oturum, HttpMethod.Delete,
            $"api/ariza/{id}");
    }

    public static Task OnaylaAsync(
        OturumBilgisi oturum, int id,
        int puan, string yorum)
    {
        return IslemAsync(
            oturum, HttpMethod.Post,
            $"api/degerlendirme/{id}/onayla",
            new { puan, yorum });
    }

    public static Task TekrarAcAsync(
        OturumBilgisi oturum, int id, string gerekce)
    {
        return IslemAsync(
            oturum, HttpMethod.Post,
            $"api/degerlendirme/{id}/tekrar-ac",
            new { aciklama = gerekce });
    }
}