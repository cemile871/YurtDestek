using YurtDestek.Core.Enums;

namespace YurtDestek.AI.Services;

public class OncelikTahminService
{
    private readonly MetinBenzerlikService _metin;

    public OncelikTahminService(MetinBenzerlikService metin)
    {
        _metin = metin;
    }

    public record Oneri(Oncelik Oncelik, string Gerekce);

    public Oneri TahminEt(string baslik, string aciklama)
    {
        string metin = " " +
            _metin.NormalizeEt(baslik + " " + aciklama) + " ";

        bool Eslesiyor(params string[] ifadeler)
        {
            return ifadeler.Any(ifade =>
                metin.Contains(
                    " " + _metin.NormalizeEt(ifade) + " ",
                    StringComparison.Ordinal));
        }

        if (Eslesiyor(
            "yangın", "duman çıkıyor", "kıvılcım",
            "kıvılcım çıkıyor", "gaz kokusu",
            "elektrik çarpıyor", "yanık kokusu"))
        {
            return new Oneri(
                Oncelik.Acil,
                "Açıklamada acil inceleme gerektirebilecek ifadeler bulundu.");
        }

        if (Eslesiyor(
            "su bastı", "boru patladı", "su akıyor",
            "kalorifer çalışmıyor", "kapı kilitlenmiyor",
            "cam kırıldı", "elektrik tamamen kesildi"))
        {
            return new Oneri(
                Oncelik.Yuksek,
                "Temel yaşam koşullarını etkileyebilecek bir arıza bildirildi.");
        }

        if (Eslesiyor(
            "boya soyulmuş", "duvar boyası soyulmuş",
            "küçük çizik", "renk değişimi",
            "kozmetik hasar"))
        {
            return new Oneri(
                Oncelik.Dusuk,
                "Açıklamada düşük öncelikli bakım ihtiyacı tespit edildi.");
        }

        return new Oneri(
            Oncelik.Normal,
            "Arıza için normal öncelik önerildi. Gerektiğinde değiştirilebilir.");
    }
}