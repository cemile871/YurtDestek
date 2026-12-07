namespace YurtDestek.Core.Interfaces;

public interface ISmsService
{
    Task<bool> SmsGonderAsync(
        string telefonNumarasi,
        string mesaj);
}