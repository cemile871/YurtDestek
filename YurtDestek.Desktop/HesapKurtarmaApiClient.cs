using System.Net;
using System.Net.Http.Json;

namespace YurtDestek.Desktop;

public record HesapIslemCevabi(
    bool Basarili,
    string Mesaj);

public static class HesapKurtarmaApiClient
{
    private static async Task<HesapIslemCevabi> GonderAsync(
        string adres, object veri)
    {
        using var cevap =
            await ApiClient.Http.PostAsJsonAsync(adres, veri);

        if (cevap.StatusCode == HttpStatusCode.TooManyRequests)
        {
            return new HesapIslemCevabi(
                false, "Biraz bekleyip tekrar deneyin.");
        }

        if (cevap.StatusCode == HttpStatusCode.BadRequest)
        {
            var hata = await cevap.Content
                .ReadFromJsonAsync<HesapIslemCevabi>();

            return new HesapIslemCevabi(
                false, hata?.Mesaj ?? "Bilgileri kontrol edin.");
        }

        cevap.EnsureSuccessStatusCode();

        return await cevap.Content
            .ReadFromJsonAsync<HesapIslemCevabi>()
            ?? throw new InvalidOperationException(
                "Sunucudan cevap alınamadı.");
    }

    public static Task<HesapIslemCevabi> KodIsteAsync(
        string kullaniciAdi, bool etkinlestirme)
    {
        int amac = etkinlestirme ? 1 : 2;

        return GonderAsync(
            "api/hesap/kod-iste",
            new { kullaniciAdi, amac });
    }

    public static Task<HesapIslemCevabi> SifreBelirleAsync(
        string kullaniciAdi,
        string kod,
        string yeniSifre,
        bool etkinlestirme)
    {
        string adres = etkinlestirme
            ? "api/hesap/hesap-etkinlestir"
            : "api/hesap/sifre-sifirla";

        return GonderAsync(
            adres,
            new { kullaniciAdi, kod, yeniSifre });
    }
}