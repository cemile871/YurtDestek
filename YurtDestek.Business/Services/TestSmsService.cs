using System.Collections.Concurrent;
using YurtDestek.Core.Interfaces;

namespace YurtDestek.Business.Services;

public class TestSmsService : ISmsService
{
    private readonly ConcurrentQueue<TestSms> _mesajlar
        = new();

    public Task<bool> SmsGonderAsync(
        string telefonNumarasi,
        string mesaj)
    {
        if (string.IsNullOrWhiteSpace(telefonNumarasi) ||
            string.IsNullOrWhiteSpace(mesaj))
        {
            return Task.FromResult(false);
        }

        _mesajlar.Enqueue(new TestSms(
            telefonNumarasi,
            mesaj,
            DateTime.UtcNow));

        while (_mesajlar.Count > 100)
        {
            _mesajlar.TryDequeue(out _);
        }

        return Task.FromResult(true);
    }

    public IReadOnlyList<TestSms> MesajlariGetir()
    {
        return _mesajlar.ToArray();
    }

    public void Temizle()
    {
        _mesajlar.Clear();
    }
}

public record TestSms(
    string TelefonNumarasi,
    string Mesaj,
    DateTime GonderimTarihi);