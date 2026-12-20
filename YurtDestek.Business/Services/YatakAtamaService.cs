using Microsoft.EntityFrameworkCore;
using YurtDestek.Core.Entities;
using YurtDestek.Data.Context;

namespace YurtDestek.Business.Services;

// Only called within the existing Serializable room/student transactions.
internal static class YatakAtamaService
{
    internal static async Task<string?> KontrolAsync(
        YurtDestekDbContext context, Oda oda, int? yatak, Ogrenci? mevcut = null)
    {
        bool ayniOda = mevcut != null && mevcut.OdaId == oda.Id;
        if (yatak is null || yatak < 1 || yatak > oda.Kapasite)
            return "Geçerli bir yatak numarası seçin.";
        int mevcutId = mevcut?.Id ?? 0;
        var digerleri = context.Ogrenciler.Where(x =>
            x.OdaId == oda.Id && x.AktifMi && x.Id != mevcutId);
        if (await digerleri.AnyAsync(x => x.YatakNumarasi == yatak))
            return "Bu yatak başka bir öğrenciye atanmış. Listeyi yenileyin.";
        if (!ayniOda && await digerleri.AnyAsync(x => x.YatakNumarasi == null))
            return "Önce bu odadaki eski öğrencilerin gerçek yatak numaralarını doğrulayın.";
        return null;
    }
}
