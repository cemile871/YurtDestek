using System.IO;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore;
using YurtDestek.Core.Entities;
using YurtDestek.Core.Enums;
using YurtDestek.Core.Interfaces;
using YurtDestek.Data.Context;

namespace YurtDestek.API.Setup;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(
        IServiceProvider services)
    {
        using var scope = services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<YurtDestekDbContext>();

        var configuration = scope.ServiceProvider
            .GetRequiredService<IConfiguration>();

        var sifreService = scope.ServiceProvider
            .GetRequiredService<ISifreService>();

        // Ariza kategorileri

        string[] kategoriler =
        {
            "Elektrik",
            "Su Tesisati",
            "Isitma",
            "Internet",
            "Mobilya",
            "Kapi ve Pencere",
            "Temizlik",
            "Aydinlatma",
            "Banyo ve Tuvalet",
            "Diger"
        };

        foreach (string kategori in kategoriler)
        {
            bool mevcut = await context.Kategoriler
                .AnyAsync(x => x.Ad == kategori);

            if (!mevcut)
            {
                context.Kategoriler.Add(new Kategori
                {
                    Ad = kategori,
                    AktifMi = true
                });
            }
        }

        await context.SaveChangesAsync();

        // Ilk yonetici hesabi

        bool yoneticiVar = await context.Kullanicilar
            .AnyAsync(x =>
                x.Rol == KullaniciRolu.Yonetici);

        if (!yoneticiVar)
        {
            string kullaniciAdi =
                configuration["Admin:KullaniciAdi"]
                ?? throw new InvalidOperationException(
                    "Yonetici kullanici adi bulunamadi.");

            string sifre =
                configuration["Admin:Sifre"]
                ?? throw new InvalidOperationException(
                    "Yonetici sifresi bulunamadi.");

            if (string.IsNullOrWhiteSpace(sifre) ||
                sifre.Length < 12 ||
                sifre.Length > 128)
            {
                throw new InvalidOperationException(
                    "Yonetici sifresi gecersiz.");
            }

            var kullanici = new Kullanici
            {
                KullaniciAdi = kullaniciAdi,
                SifreHash = sifreService.SifreHashle(sifre),
                Rol = KullaniciRolu.Yonetici,
                HesapEtkinMi = true,
                AktifMi = true
            };

            var yonetici = new Yonetici
            {
                Ad = configuration["Admin:Ad"] ?? "Yurt",
                Soyad = configuration["Admin:Soyad"]
                    ?? "Yoneticisi",

                Unvan = "Yurt Muduru",
                Kullanici = kullanici,
                AktifMi = true
            };

            context.Yoneticiler.Add(yonetici);

            await context.SaveChangesAsync();
        }
    }
}
internal static class SunumV3
{
    internal static async Task Hazirla(IServiceProvider services)
    {
        using var scope=services.CreateScope();
        var db=scope.ServiceProvider.GetRequiredService<YurtDestekDbContext>();
        var hash=scope.ServiceProvider.GetRequiredService<ISifreService>();
        var con=db.Database.GetDbConnection();
        var local=new Npgsql.NpgsqlConnectionStringBuilder(con.ConnectionString);
        if(local.Host is not ("localhost" or "127.0.0.1" or "::1") || !string.IsNullOrEmpty(local.SearchPath))
            throw new InvalidOperationException("Sunum işlemi yalnızca yerel, varsayılan şemalı PostgreSQL içindir.");
        string parola=Environment.GetEnvironmentVariable("YD_SUNUM_SIFRE")??"";
        string teknik=Environment.GetEnvironmentVariable("YD_TEKNIK_SIFRE")??"";
        if(parola.Length<16 || teknik.Length<16) throw new InvalidOperationException("Kurulum betiğini kullanın.");
        await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        async Task Sql(string sql)
        {
            await using var cmd=con.CreateCommand();
            cmd.Transaction=tx.GetDbTransaction();
            cmd.CommandText=sql;
            await cmd.ExecuteNonQueryAsync();
        }
        string[] tablolar={"Kullanicilar","Odalar","Kategoriler","Yoneticiler","Ogrenciler","Personeller","PersonelKategorileri","Arizalar","ArizaFotograflari","ArizaGecmisleri","Degerlendirmeler","Bildirimler","DogrulamaKodlari"};
        await Sql("SET LOCAL lock_timeout='5s'");
        await Sql("SET LOCAL search_path=public");
        await Sql("LOCK TABLE "+string.Join(",",tablolar.Select(t=>"\""+t+"\""))+" IN SHARE ROW EXCLUSIVE MODE");
        if(await db.Ogrenciler.AnyAsync(o=>o.OgrenciNumarasi=="270001") && await db.Kullanicilar.AnyAsync(x=>x.Rol==KullaniciRolu.Personel))
        { Console.WriteLine("Sunum zaten kurulu. Kayıtlar değiştirilmedi.");return; }
        if(!await db.Ogrenciler.AnyAsync(o=>o.OgrenciNumarasi=="260001") || !await db.Yoneticiler.AnyAsync())
            throw new InvalidOperationException("Beklenen YurtDestek deneme verisi bulunamadı. Veriler korunuyor.");
        string y="yd_yedek_"+Guid.NewGuid().ToString("N");
        await Sql("CREATE SCHEMA "+y+"; REVOKE ALL ON SCHEMA "+y+" FROM PUBLIC");
        foreach(string t in tablolar)
        {
            var ad="\""+t+"\"";
            await Sql($"CREATE TABLE {y}.{ad} AS TABLE public.{ad}; REVOKE ALL ON {y}.{ad} FROM PUBLIC");
            await Sql($"DO $$ BEGIN IF EXISTS ((TABLE public.{ad} EXCEPT ALL TABLE {y}.{ad}) UNION ALL (TABLE {y}.{ad} EXCEPT ALL TABLE public.{ad})) THEN RAISE EXCEPTION 'Yedek uyuşmuyor'; END IF; END $$;");
        }
        string klasor=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"YurtDestek");
        string yol=Path.Combine(klasor,"Yedekler",y);
        Directory.CreateDirectory(yol);
        foreach(var ad in await db.ArizaFotograflari.IgnoreQueryFilters().Select(x=>x.DosyaYolu).Distinct().ToListAsync()){
            var f=Path.GetFileName(ad);
            var src=Path.Combine(klasor,"Fotograflar",f);
            var dst=Path.Combine(yol,f);
            if(!File.Exists(src)){Console.WriteLine("Önceden eksik fotoğraf: "+f);continue;}
            File.Copy(src,dst);
            if(!File.ReadAllBytes(src).SequenceEqual(File.ReadAllBytes(dst)))throw new IOException("Fotoğraf kopyalanamadı.");
        }
        await File.WriteAllTextAsync(Path.Combine(yol,"Yedek.txt"),$"Veritabanı: {con.Database}\nPostgreSQL yedek şeması: {y}\nTablolar: {string.Join(", ",tablolar)}\nEski fotoğraflar ayrıca bu klasörde saklanır.");
        // Ayrıca okunabilir, bağımsız bir veri kopyası. Şemadaki kopya geri yükleme için saklanır.
        foreach(var t in tablolar)
        {
            await using var cmd=con.CreateCommand();
            cmd.Transaction=tx.GetDbTransaction();
            cmd.CommandText=$"SELECT row_to_json(r)::text FROM {y}.\"{t}\" r";
            await using var reader=await cmd.ExecuteReaderAsync();
            await using var file=new StreamWriter(Path.Combine(yol,t+".jsonl"));
            while(await reader.ReadAsync())await file.WriteLineAsync(reader.GetString(0));
        }
        var eski=db.Kullanicilar.Where(x=>x.Rol==KullaniciRolu.Ogrenci || x.Rol==KullaniciRolu.Personel).Select(x=>x.Id);
        await db.Bildirimler.Where(x=>x.ArizaId!=null || eski.Contains(x.KullaniciId)).ExecuteDeleteAsync();
        await db.DogrulamaKodlari.Where(x=>eski.Contains(x.KullaniciId)).ExecuteDeleteAsync();
        await db.Degerlendirmeler.IgnoreQueryFilters().ExecuteDeleteAsync();
        await db.ArizaGecmisleri.IgnoreQueryFilters().ExecuteDeleteAsync();
        await db.ArizaFotograflari.IgnoreQueryFilters().ExecuteDeleteAsync();
        await db.Arizalar.IgnoreQueryFilters().ExecuteDeleteAsync();
        await Sql("DELETE FROM public.\"PersonelKategorileri\"");
        await db.Personeller.ExecuteDeleteAsync();
        await db.Ogrenciler.ExecuteDeleteAsync();
        await db.Kullanicilar.Where(x=>x.Rol==KullaniciRolu.Ogrenci || x.Rol==KullaniciRolu.Personel).ExecuteDeleteAsync();
        var odalar=await db.Odalar.OrderBy(x=>x.Id).ToListAsync();
        var admin=await db.Yoneticiler.Where(x=>x.AktifMi).Select(x=>x.KullaniciId).FirstAsync();
        string[] adlar="Elif Zeynep Ece İrem Azra Defne Asya Yağmur Duru Selin Nehir Ceren Deniz Eylül Naz İpek Melis Sude Nisa Aylin".Split();
        string[] soy="Aydın Kaya Yıldız Demir Özkan Arslan Taş Aksoy Şahin Güneş Kurt Çelik".Split();
        var ogr=new List<Ogrenci>();
        for(int i=0;i<120;i++){
            string blok=((char)('A'+i/40)).ToString(),no=$"{i%40/8+1}{i/4%2+1:00}";
            var oda=odalar.FirstOrDefault(z=>z.Blok==blok && z.OdaNumarasi==no);
            if(oda==null){oda=new Oda{Blok=blok,OdaNumarasi=no,Kat=i%40/8+1,Kapasite=4};odalar.Add(oda);db.Odalar.Add(oda);}
            if(!oda.AktifMi || oda.Kapasite<4){
                string ek="S"+blok;
                oda=odalar.FirstOrDefault(z=>z.Blok==ek && z.OdaNumarasi==no);
                if(oda==null){oda=new Oda{Blok=ek,OdaNumarasi=no,Kat=i%40/8+1,Kapasite=4};odalar.Add(oda);db.Odalar.Add(oda);}
                if(!oda.AktifMi || oda.Kapasite<4) throw new InvalidOperationException("Sunum odaları dolu.");
            }
            string num=(270001+i).ToString();
            var o=new Ogrenci{Ad=adlar[i%20],Soyad=soy[i/20],OgrenciNumarasi=num,Telefon=$"+90500000{i+1000:0000}",Oda=oda,YatakNumarasi=i%4+1,
                Kullanici=new Kullanici{KullaniciAdi=num,Rol=KullaniciRolu.Ogrenci,HesapEtkinMi=i==0,SifreHash=i==0?hash.SifreHashle(parola):null}};
            ogr.Add(o);db.Ogrenciler.Add(o);
        }
        var kat=await db.Kategoriler.Where(x=>x.AktifMi).ToListAsync();
        string[] isim={"Elektrik","Su Tesisati","Isitma","Internet","Mobilya","Kapi ve Pencere","Temizlik","Aydinlatma","Banyo ve Tuvalet","Diger"};
        string[] uzman={"Elektrik","Su tesisatı","Isıtma","Ağ ve internet","Mobilya","Kapı ve pencere","Temizlik","Aydınlatma","Sıhhi tesisat","Genel bakım"};
        string[] bas={"Priz çalışmıyor","Musluk su damlatıyor","Kalorifer ısınmıyor","Kablosuz ağ kesiliyor","Dolap kapağı gevşedi","Pencere kapanmıyor","Koridor temizliği gerekiyor","Masa lambası yanmıyor","Duş gideri tıkalı","Perde rayı gevşedi"};
        string[] ekip={"Eren","Bahar","Yasin","Mert","Gül","Ayhan","Derya","Can","Cansu","Onur"};
        var personel=new List<Personel>();
        for(int i=0;i<10;i++){
            var k=kat.Single(x=>x.Ad==isim[i]);
            var p=new Personel{Ad=ekip[i],Soyad=soy[9-i],Telefon=$"0500000{i+4000:0000}",UzmanlikAlani=uzman[i]};
            p.UzmanlikKategorileri.Add(k);db.Personeller.Add(p);personel.Add(p);
        }
        await db.SaveChangesAsync();
        var hesap="teknik."+personel[0].Id;
        db.Kullanicilar.Add(new Kullanici{KullaniciAdi=hesap,Rol=KullaniciRolu.Personel,HesapEtkinMi=true,SifreHash=hash.SifreHashle(teknik)});
        var now=DateTime.UtcNow;
        for(int i=0;i<96;i++){
            int j=i%10;
            var o=ogr[i<4?0:(i*37)%119+1];
            var tarih=i<51 ? now.AddHours(-1-i*6-(i*13%19)) : new DateTime(now.Year,now.Month,1,10,0,0,DateTimeKind.Utc).AddMonths(-1-(i-51)/9).AddDays((i*7)%25);
            int adim=i switch{0=>2,10=>3,20=>1,30=>4,_=>(i%7) switch {0=>0,1=>1,2=>2,3=>3,_=>4}};
            var a=new Ariza{Baslik=bas[j],Aciklama=$"{o.Oda.Blok}-{o.Oda.OdaNumarasi} numaralı odada {bas[j].ToLowerInvariant()}. Kontrol edebilir misiniz?",Ogrenci=o,Oda=o.Oda,
                Kategori=kat.Single(x=>x.Ad==isim[j]),Personel=adim>=2?personel[j]:null,OlusturmaTarihi=tarih,
                Oncelik=i%13==0?Oncelik.Acil:i%3==0?Oncelik.Yuksek:Oncelik.Normal,Durum=(ArizaDurumu)(adim+1)};
            db.Arizalar.Add(a);
            for(int n=0;n<=adim;n++)a.IslemGecmisi.Add(new ArizaGecmisi{KullaniciId=n==0?o.KullaniciId:admin,EskiDurum=n==0?null:(ArizaDurumu)n,YeniDurum=(ArizaDurumu)(n+1),Aciklama=new[]{"Arıza bildirildi","İnceleniyor","Teknik ekip atandı","Çalışma başladı","Onarım tamamlandı"}[n],OlusturmaTarihi=tarih.AddMinutes(n*(i<4?10:60+i%9*15))});
            var son=a.IslemGecmisi.Last().OlusturmaTarihi;
            a.GuncellemeTarihi=son;
            if(adim==4){a.CozulmeTarihi=son;a.CozumAciklamasi="Bakım tamamlandı, kontrol edildi.";a.Degerlendirme=new Degerlendirme{Ogrenci=o,Puan=4+i%2,OlusturmaTarihi=son};}
            db.Bildirimler.Add(new Bildirim{Ariza=a,KullaniciId=o.KullaniciId,Baslik=bas[j],Mesaj=a.IslemGecmisi.Last().Aciklama,Tur=BildirimTuru.DurumDegisikligi,OlusturmaTarihi=son});
            if(i<12)db.Bildirimler.Add(new Bildirim{Ariza=a,KullaniciId=admin,Baslik=bas[j],Mesaj="Yeni arıza bildirimi",Tur=BildirimTuru.Bilgilendirme,OlusturmaTarihi=tarih});
        }
        await db.SaveChangesAsync();
        if(await db.Ogrenciler.CountAsync()!=120 || await db.Personeller.CountAsync()!=10 || await db.Arizalar.CountAsync()!=96)throw new InvalidOperationException("Sunum sayımı başarısız.");
        if(await db.ArizaGecmisleri.CountAsync()<96 || !await db.Kullanicilar.AnyAsync(x=>x.KullaniciAdi==hesap))throw new InvalidOperationException("Görevler doğrulanamadı.");
        await tx.CommitAsync();
        Console.WriteLine($"SUNUM_OK  •  270001  •  {hesap}  •  Yedek: {yol}  •  PostgreSQL: {y}");
    }
}

internal static class SunumOgrencisiV4
{
    public static async Task Ekle(IServiceProvider services)
    {
        const string no="279001",tel="+905000009901";
        using var scope=services.CreateScope();
        var db=scope.ServiceProvider.GetRequiredService<YurtDestekDbContext>();
        var hash=scope.ServiceProvider.GetRequiredService<ISifreService>();
        var bag=new Npgsql.NpgsqlConnectionStringBuilder(db.Database.GetDbConnection().ConnectionString);
        if(bag.Host is not ("localhost" or "127.0.0.1" or "::1") || !string.IsNullOrEmpty(bag.SearchPath))
            throw new InvalidOperationException("Yalnızca yerel sunum veritabanı desteklenir.");
        string parola=Environment.GetEnvironmentVariable("YD_PAROLA_V4")??"";
        Environment.SetEnvironmentVariable("YD_PAROLA_V4",null);
        if(parola.Length is <12 or >64 || parola.Trim()!=parola)throw new InvalidOperationException("Geçersiz sunum şifresi.");
        await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        if(!await db.Ogrenciler.AnyAsync(x=>x.OgrenciNumarasi=="270001" && x.Telefon=="+905000001000"))
            throw new InvalidOperationException("V3 sunum verisi tanınmadı. Kayıtlar korunuyor.");
        var eski=await db.Ogrenciler.Include(x=>x.Kullanici).SingleOrDefaultAsync(x=>x.OgrenciNumarasi==no);
        if(eski!=null){
            if(eski.Telefon!=tel || eski.Kullanici.KullaniciAdi!=no || eski.Ad!="Mina" || eski.Soyad!="Ergin")
                throw new InvalidOperationException("Öğrenci numarası kullanımda. Hiçbir kayıt değiştirilmedi.");
            Console.WriteLine("V4_MEVCUT 279001 zaten kayıtlı. Önceki şifre geçerli, yeni şifre uygulanmadı.");
            return;
        }
        if(await db.Kullanicilar.AnyAsync(x=>x.KullaniciAdi==no) || await db.Ogrenciler.AnyAsync(x=>x.Telefon==tel))
            throw new InvalidOperationException("Numara veya telefon başka bir hesaba ait.");
        var odalar=await db.Odalar.Include(x=>x.Ogrenciler).Where(x=>x.AktifMi).OrderBy(x=>x.Id).ToListAsync();
        var oda=odalar.FirstOrDefault(x=>x.Ogrenciler.All(o=>!o.AktifMi));
        if(oda==null){
            if(await db.Odalar.AnyAsync(x=>x.Blok=="S" && x.OdaNumarasi=="101"))
                throw new InvalidOperationException("Boş oda bulunamadı. S-101 kullanımda.");
            oda=new Oda{Blok="S",OdaNumarasi="101",Kat=1,Kapasite=4};
            db.Odalar.Add(oda);
        }
        var admin=await db.Yoneticiler.Where(x=>x.AktifMi).Select(x=>x.KullaniciId).FirstAsync();
        var kat=await db.Kategoriler.Where(k=>k.AktifMi).ToListAsync();
        var ekip=await db.Personeller.Include(p=>p.UzmanlikKategorileri).Where(p=>p.AktifMi).OrderBy(p=>p.Id).ToListAsync();
        var now=DateTime.UtcNow;
        var o=new Ogrenci{Ad="Mina",Soyad="Ergin",OgrenciNumarasi=no,Telefon=tel,Oda=oda,YatakNumarasi=1,KayitTarihi=now.AddDays(-15),
            Kullanici=new Kullanici{KullaniciAdi=no,Rol=KullaniciRolu.Ogrenci,HesapEtkinMi=true,SifreHash=hash.SifreHashle(parola)}};
        db.Ogrenciler.Add(o);
        await db.SaveChangesAsync();
        var ornekler=new[]{
            ("Mobilya","Dolap menteşesi gevşedi","Dolabın üst kapağı kapanmıyor.",Oncelik.Normal,1),
            ("Internet","Kablosuz bağlantı kesiliyor","Çalışma masasında bağlantı sık sık kopuyor.",Oncelik.Normal,2),
            ("Elektrik","Masa prizi çalışmıyor","Pencere yanındaki prizde elektrik yok.",Oncelik.Yuksek,3),
            ("Su Tesisati","Musluk damlatıyor","Lavabo musluğu kapalıyken su sızdırıyor.",Oncelik.Yuksek,4),
            ("Aydinlatma","Tavan lambası yanmıyor","Girişteki lamba yanmıyor.",Oncelik.Normal,5)
        };
        foreach(var (kategori,baslik,aciklama,oncelik,adim) in ornekler){
            var k=kat.Single(x=>x.Ad==kategori);
            var gorevli=adim<3?null:ekip.Where(x=>x.UzmanlikKategorileri.Any(z=>z.Id==k.Id))
                .OrderByDescending(x=>x.Ad=="Eren" && x.Soyad=="Güneş").First();
            var tarih=now.AddHours(-1-(adim-1)*(adim-1)*8);
            var a=new Ariza{Ogrenci=o,Oda=oda,Kategori=k,Personel=gorevli,Baslik=baslik,Aciklama=aciklama,
                Durum=(ArizaDurumu)adim,Oncelik=oncelik,OlusturmaTarihi=tarih};
            var adimlar=new[]{"Arıza bildirildi","İncelemeye alındı","Teknik ekip atandı","İşlem başladı","Lamba değiştirildi ve kontrol edildi."};
            for(int i=0;i<adim;i++)a.IslemGecmisi.Add(new ArizaGecmisi{KullaniciId=i==0?o.KullaniciId:admin,
                EskiDurum=i==0?null:(ArizaDurumu)i,YeniDurum=(ArizaDurumu)(i+1),Aciklama=adimlar[i],OlusturmaTarihi=tarih.AddHours(i)});
            a.GuncellemeTarihi=tarih.AddHours(adim-1);
            if(adim==5){a.CozulmeTarihi=a.GuncellemeTarihi;a.CozumAciklamasi=adimlar[4];}
            db.Arizalar.Add(a);
            db.Bildirimler.Add(new Bildirim{KullaniciId=o.KullaniciId,Ariza=a,Baslik=baslik,Mesaj=adimlar[adim-1],Tur=BildirimTuru.DurumDegisikligi,OlusturmaTarihi=tarih.AddHours(adim-1)});
        }
        await db.SaveChangesAsync();
        var hesap=await db.Kullanicilar.AsNoTracking().SingleAsync(x=>x.KullaniciAdi==no);
        if(!hesap.AktifMi || !hesap.HesapEtkinMi || !hash.SifreDogrula(parola,hesap.SifreHash??"") ||
            await db.Arizalar.CountAsync(x=>x.OgrenciId==o.Id)!=5 || await db.Bildirimler.CountAsync(x=>x.KullaniciId==hesap.Id)!=5)
            throw new InvalidOperationException("Sunum hesabı doğrulanamadı. Ekleme iptal edildi.");
        await tx.CommitAsync();
        Console.WriteLine($"V4_OK  Mina Ergin  |  279001  |  {oda.Blok}-{oda.OdaNumarasi}  |  5 arıza");
    }
}
