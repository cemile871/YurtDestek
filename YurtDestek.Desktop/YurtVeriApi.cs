using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace YurtDestek.Desktop;

internal static class YurtVeriApi
{
    internal static async Task<T> Getir<T>(OturumBilgisi oturum, string adres, CancellationToken ct = default) where T:class
    {
        using var istek = new HttpRequestMessage(HttpMethod.Get,adres);
        istek.Headers.Authorization = new AuthenticationHeaderValue("Bearer",oturum.Token);
        using var cevap = await ApiClient.Http.SendAsync(istek,ct);
        cevap.EnsureSuccessStatusCode();
        var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        json.Converters.Add(new JsonStringEnumConverter());
        return await cevap.Content.ReadFromJsonAsync<T>(json,ct) ?? throw new InvalidOperationException("Yanıt alınamadı.");
    }
}
internal sealed record ProfilVerisi(string KullaniciAdi,string? OgrenciNumarasi,string? Blok,string? OdaNumarasi,int? YatakNumarasi,int? Kat,string? TelefonMaskesi,bool? HesapEtkinMi,string? Telefon=null);
internal sealed record BildirimSayisi(int Sayi);
internal sealed record BildirimSayfasi(List<BildirimKaydi> Kayitlar,int Toplam,int Okunmamis);
internal sealed record OzetGrubu(string Ad,int Sayi);
internal sealed record GunVerisi(string Gun,int Yeni,int Cozulen);
internal sealed record OperasyonVerisi(int Acik,int BugunYeni,int Acil,int Atanmamis,int Islemde,int Gecikmis,int BugunCozulen,
    List<GunVerisi> Gunler,List<OzetGrubu> Bloklar,List<OzetGrubu> Kategoriler,List<OzetGrubu> Personeller,
    List<ArizaApiKaydi> Kritik,List<ArizaApiKaydi> Son,List<ArizaApiKaydi> Tekrar);
