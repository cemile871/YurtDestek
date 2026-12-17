using Microsoft.ML;
using Microsoft.ML.Data;

namespace YurtDestek.AI.Services;

public sealed class KategoriTahminService
{
    public sealed class Satir
    {
        public string Metin { get; set; } = "";
        public string Kategori { get; set; } = "";
    }

    public sealed class Cikti
    {
        [ColumnName("PredictedLabel")]
        public string Tahmin { get; set; } = "";
    }

    private readonly MLContext ml = new(seed: 42);
    private readonly ITransformer model;
    private readonly MetinBenzerlikService metin;
    private readonly HashSet<string> sozluk;

    public KategoriTahminService(
        MetinBenzerlikService metin)
    {
        this.metin = metin;

        var satirlar = KategoriVerisi.Egitim
            .Select(x => new Satir
            {
                Metin = metin.NormalizeEt(x.Metin),
                Kategori = x.Kategori
            }).ToArray();

        sozluk = satirlar
            .SelectMany(x => x.Metin.Split(' '))
            .ToHashSet();

        var veri = ml.Data.LoadFromEnumerable(satirlar);

        var akis = ml.Transforms.Conversion
            .MapValueToKey("Label", "Kategori")
            .Append(ml.Transforms.Text.FeaturizeText(
                "Features", "Metin"))
            .Append(ml.MulticlassClassification.Trainers
                .SdcaMaximumEntropy())
            .Append(ml.Transforms.Conversion
                .MapKeyToValue("PredictedLabel"));

        model = akis.Fit(veri);
    }

    public string? TahminEt(string girdi)
    {
        string temiz = metin.NormalizeEt(girdi);

        if (!temiz.Split(' ').Any(sozluk.Contains))
        {
            return null;
        }

        using var motor =
            ml.Model.CreatePredictionEngine<Satir, Cikti>(
                model);

        return motor.Predict(new Satir
        {
            Metin = temiz
        }).Tahmin;
    }
}