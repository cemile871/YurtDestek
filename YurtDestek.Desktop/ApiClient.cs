using System.Net;
using System.Net.Http;
using System.Net.Http.Json;

namespace YurtDestek.Desktop;

public record OturumBilgisi(
    bool Basarili,
    string Token,
    int KullaniciId,
    string AdSoyad,
    string Rol);

public static class ApiClient
{
    public static HttpClient Http { get; } = new()
    {
        BaseAddress = new Uri("https://localhost:7160/"),
        Timeout = TimeSpan.FromSeconds(30)
    };

    public static async Task<OturumBilgisi?> GirisYapAsync(
        string kullaniciAdi, string sifre)
    {
        using var cevap = await Http.PostAsJsonAsync(
            "api/hesap/giris",
            new { kullaniciAdi, sifre });

        if (cevap.StatusCode == HttpStatusCode.Unauthorized)
            return null;

        if (cevap.StatusCode == HttpStatusCode.TooManyRequests)
            throw new InvalidOperationException(
                "Çok fazla giriş denemesi yapıldı. Biraz bekleyin.");

        cevap.EnsureSuccessStatusCode();

        return await cevap.Content
            .ReadFromJsonAsync<OturumBilgisi>();
    }
}