using Xunit;
using Xunit.Abstractions;
using YurtDestek.AI.Services;

namespace YurtDestek.Tests;

public class KategoriTahminTests
{
    private readonly ITestOutputHelper _output;

    public KategoriTahminTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void AyrilmisOrnekleriOlc()
    {
        var metin = new MetinBenzerlikService();
        var model = new KategoriTahminService(metin);

        Assert.Null(model.TahminEt("xyzxyz"));

        var egitim = KategoriVerisi.Egitim
            .Select(x => metin.NormalizeEt(x.Metin))
            .ToHashSet();

        int dogru = 0;

        foreach (var x in KategoriVerisi.Kontrol)
        {
            Assert.DoesNotContain(
                metin.NormalizeEt(x.Metin), egitim);

            var sonuc = model.TahminEt(x.Metin);

            if (sonuc == x.Kategori)
            {
                dogru++;
            }
            else
            {
                _output.WriteLine(
                    $"{x.Metin} | Beklenen: {x.Kategori} | " +
                    $"Tahmin: {sonuc ?? "Yok"}");
            }
        }

        int toplam = KategoriVerisi.Kontrol.Length;

        double basari = 100.0 * dogru / toplam;

        _output.WriteLine($"Dogru: {dogru}/{toplam}");
        _output.WriteLine($"Basari: %{basari:F1}");

        Assert.True(dogru > 0);
    }
}