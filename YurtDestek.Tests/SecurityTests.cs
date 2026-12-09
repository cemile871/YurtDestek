using System.Security.Cryptography;
using Xunit;
using YurtDestek.Business.Security;
using YurtDestek.Business.Services;

namespace YurtDestek.Tests;

public class SecurityTests
{
    [Fact]
    public void Sifre_Dogruysa_GirisDogrulanmali()
    {
        var servis = new SifreService();

        string hash = servis.SifreHashle("Test1234!");

        Assert.True(
            servis.SifreDogrula("Test1234!", hash));
    }

    [Fact]
    public void YanlisSifre_Reddedilmeli()
    {
        var servis = new SifreService();

        string hash = servis.SifreHashle("Test1234!");

        Assert.False(
            servis.SifreDogrula("YanlisSifre", hash));
    }

    [Fact]
    public void AyniSifre_FarkliHashUretmeli()
    {
        var servis = new SifreService();

        string hash1 = servis.SifreHashle("Test1234!");
        string hash2 = servis.SifreHashle("Test1234!");

        Assert.NotEqual(hash1, hash2);
    }

    [Fact]
    public void Sifre_AcikMetinSaklanmamali()
    {
        var servis = new SifreService();

        string sifre = "Test1234!";
        string hash = servis.SifreHashle(sifre);

        Assert.NotEqual(sifre, hash);
    }

    private DogrulamaKodService KodServisiOlustur()
    {
        string anahtar = Convert.ToBase64String(
            RandomNumberGenerator.GetBytes(32));

        return new DogrulamaKodService(anahtar);
    }

    [Fact]
    public void DogrulamaKodu_AltiHaneliOlmali()
    {
        var servis = KodServisiOlustur();

        string kod = servis.KodUret();

        Assert.Equal(6, kod.Length);
        Assert.All(kod, c => Assert.True(char.IsDigit(c)));
    }

    [Fact]
    public void DogruKod_KabulEdilmeli()
    {
        var servis = KodServisiOlustur();

        string kod = servis.KodUret();
        string hash = servis.KodHashle(kod, 1, 1);

        Assert.True(
            servis.KodDogrula(kod, hash, 1, 1));
    }

    [Fact]
    public void YanlisKod_Reddedilmeli()
    {
        var servis = KodServisiOlustur();

        string hash = servis.KodHashle("123456", 1, 1);

        Assert.False(
            servis.KodDogrula("654321", hash, 1, 1));
    }

    [Fact]
    public void BaskaKullanicininKodu_Reddedilmeli()
    {
        var servis = KodServisiOlustur();

        string hash = servis.KodHashle("123456", 1, 1);

        Assert.False(
            servis.KodDogrula("123456", hash, 2, 1));
    }

    [Fact]
    public void FarkliIslemAmaci_Reddedilmeli()
    {
        var servis = KodServisiOlustur();

        string hash = servis.KodHashle("123456", 1, 1);

        Assert.False(
            servis.KodDogrula("123456", hash, 1, 2));
    }

    [Fact]
    public async Task TestSms_MesajiKaydetmeli()
    {
        var servis = new TestSmsService();

        bool sonuc = await servis.SmsGonderAsync(
            "TEST-TELEFON",
            "Dogrulama kodunuz: 123456");

        Assert.True(sonuc);
        Assert.Single(servis.MesajlariGetir());
    }
}