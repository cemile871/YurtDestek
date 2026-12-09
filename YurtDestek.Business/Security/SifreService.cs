using System.Security.Cryptography;
using YurtDestek.Core.Interfaces;

namespace YurtDestek.Business.Security;

public class SifreService : ISifreService
{
    private const int SaltBoyutu = 16;
    private const int HashBoyutu = 32;
    private const int Iterasyon = 600000;

    public string SifreHashle(string sifre)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sifre);

        byte[] salt =
            RandomNumberGenerator.GetBytes(SaltBoyutu);

        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
            sifre,
            salt,
            Iterasyon,
            HashAlgorithmName.SHA256,
            HashBoyutu);

        return $"PBKDF2${Iterasyon}$" +
            $"{Convert.ToBase64String(salt)}$" +
            $"{Convert.ToBase64String(hash)}";
    }

    public bool SifreDogrula(
        string sifre,
        string sifreHash)
    {
        if (string.IsNullOrEmpty(sifre) ||
            string.IsNullOrEmpty(sifreHash))
        {
            return false;
        }

        try
        {
            string[] parcalar = sifreHash.Split('$');

            if (parcalar.Length != 4 ||
                parcalar[0] != "PBKDF2")
            {
                return false;
            }

            if (!int.TryParse(parcalar[1], out int iterasyon) ||
                iterasyon < 100000 ||
                iterasyon > 2000000)
            {
                return false;
            }

            byte[] salt =
                Convert.FromBase64String(parcalar[2]);

            byte[] eskiHash =
                Convert.FromBase64String(parcalar[3]);

            if (salt.Length != SaltBoyutu ||
                eskiHash.Length != HashBoyutu)
            {
                return false;
            }

            byte[] yeniHash = Rfc2898DeriveBytes.Pbkdf2(
                sifre,
                salt,
                iterasyon,
                HashAlgorithmName.SHA256,
                HashBoyutu);

            return CryptographicOperations.FixedTimeEquals(
                eskiHash,
                yeniHash);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}