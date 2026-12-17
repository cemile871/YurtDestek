using Xunit;
using YurtDestek.AI.Services;

namespace YurtDestek.Tests;

public class MetinBenzerlikTests
{
    private readonly MetinBenzerlikService
        _service = new();

    [Fact]
    public void AyniMetinler_TamBenzerlikDonmeli()
    {
        double sonuc = _service.BenzerlikHesapla(
            "Kalorifer isinmiyor",
            "Kalorifer isinmiyor");

        Assert.Equal(1.0, sonuc);
    }

    [Fact]
    public void FarkliMetinler_SifirDonmeli()
    {
        double sonuc = _service.BenzerlikHesapla(
            "Musluk su damlatiyor",
            "Internet baglantisi kesildi");

        Assert.Equal(0.0, sonuc);
    }

    [Fact]
    public void TurkceKarakterler_NormalizeEdilmeli()
    {
        double sonuc = _service.BenzerlikHesapla(
            "Kalorifer ısınmıyor",
            "Kalorifer isinmiyor");

        Assert.Equal(1.0, sonuc);
    }

    [Fact]
    public void BosMetin_SifirDonmeli()
    {
        double sonuc = _service.BenzerlikHesapla(
            "",
            "Kalorifer isinmiyor");

        Assert.Equal(0.0, sonuc);
    }

    [Fact]
    public void BuyukKucukHarf_FarkEtmemeli()
    {
        double sonuc = _service.BenzerlikHesapla(
            "MUSLUK BOZUK",
            "musluk bozuk");

        Assert.Equal(1.0, sonuc);
    }

    [Fact]
    public void NoktalamaIsaretleri_FarkEtmemeli()
    {
        double sonuc = _service.BenzerlikHesapla(
            "Priz calismiyor!",
            "Priz calismiyor.");

        Assert.Equal(1.0, sonuc);
    }

    [Fact]
    public void KismenBenzerMetinler_OranDonmeli()
    {
        double sonuc = _service.BenzerlikHesapla(
            "Kalorifer isinmiyor",
            "Kalorifer isinmiyor oda soguk");

        Assert.Equal(0.5, sonuc);
    }
}