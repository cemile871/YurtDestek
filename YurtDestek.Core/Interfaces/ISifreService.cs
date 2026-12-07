namespace YurtDestek.Core.Interfaces;

public interface ISifreService
{
    string SifreHashle(string sifre);

    bool SifreDogrula(
        string sifre,
        string sifreHash);
}