using System.Security.Cryptography;
using System.Text;

namespace YurtDestek.Business.Security;

public class DogrulamaKodService
{
    private readonly byte[] _anahtar;

    public DogrulamaKodService(string gizliAnahtar)
    {
        _anahtar = Convert.FromBase64String(gizliAnahtar);

        if (_anahtar.Length < 32)
        {
            throw new ArgumentException(
                "Gizli anahtar en az 32 bayt olmalidir.");
        }
    }

    public string KodUret()
    {
        return RandomNumberGenerator
            .GetInt32(0, 1000000)
            .ToString("D6");
    }

    public string KodHashle(
        string kod,
        int kullaniciId,
        int amac)
    {
        string veri = $"{kullaniciId}:{amac}:{kod}";

        byte[] hash = HMACSHA256.HashData(
            _anahtar,
            Encoding.UTF8.GetBytes(veri));

        return Convert.ToBase64String(hash);
    }

    public bool KodDogrula(
        string kod,
        string kodHash,
        int kullaniciId,
        int amac)
    {
        if (string.IsNullOrWhiteSpace(kod) ||
            kod.Length != 6 ||
            !kod.All(c => c >= '0' && c <= '9'))
        {
            return false;
        }

        try
        {
            byte[] beklenen =
                Convert.FromBase64String(kodHash);

            byte[] hesaplanan =
                Convert.FromBase64String(
                    KodHashle(kod, kullaniciId, amac));

            return CryptographicOperations
                .FixedTimeEquals(beklenen, hesaplanan);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}