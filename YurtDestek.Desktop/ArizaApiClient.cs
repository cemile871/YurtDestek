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
public static class ArizaApiClient
{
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