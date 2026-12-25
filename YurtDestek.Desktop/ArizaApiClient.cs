using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using YurtDestek.Core.Enums;

namespace YurtDestek.Desktop;

public record ArizaApiKaydi(
    int Id,
    string Baslik,
    string Aciklama,
    string Kategori,
    ArizaDurumu Durum,
    Oncelik Oncelik,
    DateTime OlusturmaTarihi)
{
    public int KategoriId { get; init; }
    public string OgrenciAdSoyad { get; init; } = "";
    public string OdaNumarasi { get; init; } = "";
    public string Blok { get; init; } = "";
    public string? PersonelAdSoyad { get; init; }
    public string? CozumAciklamasi { get; init; }
    public DateTime? CozulmeTarihi { get; init; }
}
public record ArizaSayfaCevabi(List<ArizaApiKaydi> Kayitlar, int Toplam, int Acik, int Cozulmus,
    int AcilAcik, int Gecikmis, int FiltreliToplam, int Sayfa,
    List<string> Kategoriler, List<string> Bloklar, List<string> Personeller);

public static class ArizaApiClient
{
    public static async Task<ArizaSayfaCevabi> SayfaAsync(OturumBilgisi oturum, int sayfa, int durum,
        int oncelik, int siralama, string kategori, string blok, string personel, string arama, CancellationToken ct, int sayfaBoyutu = 50, string kapsam = "sayfa")
    {
        var url = $"api/ariza/{kapsam}?sayfa={sayfa}&durum={durum}&oncelik={oncelik}&siralama={siralama}&sayfaBoyutu={sayfaBoyutu}" +
            $"&kategori={Uri.EscapeDataString(kategori)}&blok={Uri.EscapeDataString(blok)}" +
            $"&personel={Uri.EscapeDataString(personel)}&arama={Uri.EscapeDataString(arama)}";
        using var istek = new HttpRequestMessage(HttpMethod.Get, url);
        istek.Headers.Authorization = new AuthenticationHeaderValue("Bearer", oturum.Token);
        using var cevap = await ApiClient.Http.SendAsync(istek, ct);
        cevap.EnsureSuccessStatusCode();
        var ayarlar = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        ayarlar.Converters.Add(new JsonStringEnumConverter());
        return await cevap.Content.ReadFromJsonAsync<ArizaSayfaCevabi>(ayarlar, ct)
            ?? throw new InvalidOperationException("Sunucudan yanıt alınamadı.");
    }

    public static async Task<List<ArizaApiKaydi>> ListeleAsync(
        OturumBilgisi oturum)
    {
        using var istek = new HttpRequestMessage(
            HttpMethod.Get, "api/ariza");

        istek.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer", oturum.Token);

        using var cevap = await ApiClient.Http.SendAsync(istek);

        cevap.EnsureSuccessStatusCode();

        var ayarlar = new JsonSerializerOptions(
            JsonSerializerDefaults.Web);

        ayarlar.Converters.Add(new JsonStringEnumConverter());

        return await cevap.Content
            .ReadFromJsonAsync<List<ArizaApiKaydi>>(ayarlar)
            ?? new List<ArizaApiKaydi>();
    }
}
