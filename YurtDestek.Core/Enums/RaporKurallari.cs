namespace YurtDestek.Core.Enums;

public static class RaporKurallari
{
    public static int SayfaBoyutu(int istenen) => istenen is 25 or 50 or 100 ? istenen : 50;
    public static int Sayfa(int istenen, int toplam, int boyut) =>
        Math.Clamp(istenen, 0, Math.Max(0, (Math.Max(0, toplam) - 1) / SayfaBoyutu(boyut)));
    // Yurt raporları Türkiye yerel gününe göre (UTC+3).
    public static DateTime TurkiyeGunBaslangici(DateTime utc) =>
        DateTime.SpecifyKind(utc.ToUniversalTime().AddHours(3).Date.AddHours(-3), DateTimeKind.Utc);
    public static string TelefonMaskele(string? telefon) =>
        string.IsNullOrWhiteSpace(telefon) ? "Kayıt yok" :
        telefon.Length <= 4 ? "••••" : "•••• ••• " + telefon[^4..];
}
