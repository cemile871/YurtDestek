using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace YurtDestek.AI.Services;

public class MetinBenzerlikService
{
    private static readonly HashSet<string>
        GereksizKelimeler = new()
    {
        "ve", "veya", "bir", "bu", "su",
        "icin", "ile", "cok", "daha",
        "da", "de", "var", "olan",
        "olarak", "ben", "benim",
        "lutfen", "acaba"
    };

    public string NormalizeEt(string? metin)
    {
        if (string.IsNullOrWhiteSpace(metin))
        {
            return string.Empty;
        }

        metin = metin.ToLower(
            new CultureInfo("tr-TR"));

        metin = metin
            .Replace('ı', 'i')
            .Replace('ş', 's')
            .Replace('ğ', 'g')
            .Replace('ü', 'u')
            .Replace('ö', 'o')
            .Replace('ç', 'c');

        metin = metin.Normalize(
            NormalizationForm.FormC);

        metin = Regex.Replace(
            metin, @"[^\p{L}\p{N}\s]", " ");

        metin = Regex.Replace(
            metin, @"\s+", " ");

        return metin.Trim();
    }

    public HashSet<string> KelimeleriGetir(
        string? metin)
    {
        return NormalizeEt(metin)
            .Split(
                ' ',
                StringSplitOptions.RemoveEmptyEntries)
            .Where(x =>
                x.Length > 1 &&
                !GereksizKelimeler.Contains(x))
            .ToHashSet();
    }

    public double BenzerlikHesapla(
        string? birinciMetin,
        string? ikinciMetin)
    {
        var birinci =
            KelimeleriGetir(birinciMetin);

        var ikinci =
            KelimeleriGetir(ikinciMetin);

        if (birinci.Count == 0 ||
            ikinci.Count == 0)
        {
            return 0;
        }

        int ortakKelimeSayisi =
            birinci.Intersect(ikinci).Count();

        int toplamKelimeSayisi =
            birinci.Union(ikinci).Count();

        return Math.Round(
            (double)ortakKelimeSayisi /
            toplamKelimeSayisi, 4);
    }
}