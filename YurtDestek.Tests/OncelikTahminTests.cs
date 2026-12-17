using Xunit;
using YurtDestek.AI.Services;
using YurtDestek.Core.Enums;

namespace YurtDestek.Tests;

public class OncelikTahminTests
{
    private readonly OncelikTahminService _service =
        new(new MetinBenzerlikService());

    [Theory]
    [InlineData("Priz", "Prizden kıvılcım çıkıyor.", Oncelik.Acil)]
    [InlineData("Gaz", "Odada gaz kokusu var.", Oncelik.Acil)]
    [InlineData("Tesisat", "Odayı su bastı.", Oncelik.Yuksek)]
    [InlineData("Pencere", "Cam kırıldı.", Oncelik.Yuksek)]
    [InlineData("İnternet", "Wifi çalışmıyor.", Oncelik.Normal)]
    [InlineData("Dolap", "Dolabın rafı kırıldı.", Oncelik.Normal)]
    [InlineData("Duvar", "Duvar boyası soyulmuş.", Oncelik.Dusuk)]
    [InlineData("Masa", "Küçük çizik var.", Oncelik.Dusuk)]
    [InlineData("Priz", "Kıvılcım çıkıyor ve küçük çizik var.", Oncelik.Acil)]
    public void OncelikDogruBelirlenmeli(
        string baslik,
        string aciklama,
        Oncelik beklenen)
    {
        var sonuc = _service.TahminEt(baslik, aciklama);

        Assert.Equal(beklenen, sonuc.Oncelik);
        Assert.False(string.IsNullOrWhiteSpace(sonuc.Gerekce));
    }
}