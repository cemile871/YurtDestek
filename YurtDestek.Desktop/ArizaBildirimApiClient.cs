using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace YurtDestek.Desktop;

public record KategoriSecenek(int Id, string Ad);

public record KategoriTahmini(
    bool OneriVar, int? KategoriId, string? Kategori);

public record OncelikTahmini(
    int OncelikId, string Oncelik, string Gerekce);

public record ArizaKayitCevabi(
    bool Basarili, string Mesaj, int? ArizaId);
public record BenzerArizaKaydi(
    int ArizaId,
    string Baslik,
    string Aciklama,
    string Kategori,
    double BenzerlikPuani,
    DateTime Tarih);
public static class ArizaBildirimApiClient
{
    private static async Task<T> IstekAsync<T>(
        OturumBilgisi oturum,
        HttpMethod metod,
        string adres,
        object? veri = null, CancellationToken ct = default) where T : class
    {
        using var istek = new HttpRequestMessage(metod, adres);

        istek.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", oturum.Token);

        if (veri != null)
            istek.Content = JsonContent.Create(veri);

        using var cevap = await ApiClient.Http.SendAsync(istek, ct);

        cevap.EnsureSuccessStatusCode();

        return await cevap.Content.ReadFromJsonAsync<T>(cancellationToken: ct)
            ?? throw new InvalidOperationException(
                "Sunucudan geçerli cevap alınamadı.");
    }

    public static Task<List<KategoriSecenek>> KategorilerAsync(
        OturumBilgisi oturum)
    {
        return IstekAsync<List<KategoriSecenek>>(
            oturum, HttpMethod.Get, "api/kategori");
    }

    public static Task<KategoriTahmini> KategoriTahminAsync(
        OturumBilgisi oturum, string baslik, string aciklama, CancellationToken ct = default)
    {
        return IstekAsync<KategoriTahmini>(
            oturum, HttpMethod.Post,
            "api/yapay-zeka/kategori-tahmin",
            new { baslik, aciklama }, ct);
    }

    public static Task<OncelikTahmini> OncelikTahminAsync(
        OturumBilgisi oturum, string baslik, string aciklama, CancellationToken ct = default)
    {
        return IstekAsync<OncelikTahmini>(
            oturum, HttpMethod.Post,
            "api/yapay-zeka/oncelik-tahmin",
            new { baslik, aciklama }, ct);
    }

    public static Task<ArizaKayitCevabi> KaydetAsync(
        OturumBilgisi oturum,
        string baslik, string aciklama,
        int kategoriId, int oncelik)
    {
        return IstekAsync<ArizaKayitCevabi>(
            oturum, HttpMethod.Post, "api/ariza",
            new { baslik, aciklama, kategoriId, oncelik });
    }
    public static Task<List<BenzerArizaKaydi>> BenzerArizalariGetirAsync(
    OturumBilgisi oturum,
    string baslik,
    string aciklama)
    {
        return IstekAsync<List<BenzerArizaKaydi>>(
            oturum,
            HttpMethod.Post,
            "api/yapay-zeka/benzer-arizalar",
            new { baslik, aciklama });
    }
}