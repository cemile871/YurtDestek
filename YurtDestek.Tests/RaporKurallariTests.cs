using YurtDestek.Core.Enums;
namespace YurtDestek.Tests;
public class RaporKurallariTests
{
    [Theory]
    [InlineData(25,25)][InlineData(50,50)][InlineData(100,100)][InlineData(0,50)][InlineData(999,50)]
    public void SayfaBoyutuSinirli(int giris,int sonuc) => Assert.Equal(sonuc,RaporKurallari.SayfaBoyutu(giris));
    [Theory]
    [InlineData(-1,100,25,0)][InlineData(20,51,25,2)][InlineData(2,0,50,0)][InlineData(1,50,50,0)]
    public void SayfaSiniri(int sayfa,int toplam,int boyut,int sonuc) => Assert.Equal(sonuc,RaporKurallari.Sayfa(sayfa,toplam,boyut));
    [Fact] public void GunTurkiyeSaatineGore() =>
        Assert.Equal(new DateTime(2026,12,22,21,0,0,DateTimeKind.Utc),RaporKurallari.TurkiyeGunBaslangici(new DateTime(2026,12,23,3,0,0,DateTimeKind.Utc)));
    [Fact] public void TelefonGizlenir() => Assert.Equal("•••• ••• 1234",RaporKurallari.TelefonMaskele("05555551234"));
}
