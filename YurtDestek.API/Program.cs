using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using YurtDestek.API.Security;
using YurtDestek.API.Setup;
using YurtDestek.Business.Security;
using YurtDestek.Business.Services;
using YurtDestek.Core.Interfaces;
using YurtDestek.Data.Context;
using YurtDestek.Data.Repositories;
using YurtDestek.AI.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

var connectionString =
    builder.Configuration.GetConnectionString(
        "YurtDestekConnection")
    ?? throw new InvalidOperationException(
        "Veritabani baglanti bilgisi bulunamadi.");

builder.Services.AddDbContext<YurtDestekDbContext>(
    options => options.UseNpgsql(connectionString));

// Repository

builder.Services.AddScoped(
    typeof(IRepository<>),
    typeof(Repository<>));

// Guvenlik servisleri

builder.Services.AddSingleton<
    ISifreService, SifreService>();

var otpKey = builder.Configuration["Otp:Key"]
    ?? throw new InvalidOperationException(
        "OTP anahtari bulunamadi.");

builder.Services.AddSingleton(
    new DogrulamaKodService(otpKey));

// Test SMS yalnizca gelistirme ortaminda

if (!builder.Environment.IsDevelopment())
{
    throw new InvalidOperationException(
        "Gercek SMS servisi henuz yapilandirilmadi.");
}

builder.Services.AddSingleton<TestSmsService>();

builder.Services.AddSingleton<ISmsService>(
    sp => sp.GetRequiredService<TestSmsService>());

builder.Services.AddScoped<DogrulamaService>();
builder.Services.AddScoped<HesapService>();
builder.Services.AddScoped<OdaService>();
builder.Services.AddScoped<OgrenciService>();
builder.Services.AddScoped<PersonelService>();
builder.Services.AddScoped<ArizaService>();
builder.Services.AddScoped<ArizaYonetimService>();
builder.Services.AddScoped<BildirimService>();
builder.Services.AddScoped<DegerlendirmeService>();
builder.Services.AddScoped<FotografService>();
builder.Services.AddSingleton<MetinBenzerlikService>();
builder.Services.AddSingleton<KategoriTahminService>();
builder.Services.AddSingleton<OncelikTahminService>();
builder.Services.AddScoped<BenzerArizaService>();
builder.Services.AddScoped<AyniOdaBenzerArizaService>();

builder.Services.AddSingleton<JwtService>();

// JWT kimlik dogrulama

var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException(
        "JWT anahtari bulunamadi.");

byte[] jwtBytes = Convert.FromBase64String(jwtKey);

if (jwtBytes.Length < 32)
{
    throw new InvalidOperationException(
        "JWT anahtari cok kisa.");
}

builder.Services
    .AddAuthentication(
        JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,

                ValidIssuer = JwtService.Issuer,
                ValidAudience = JwtService.Audience,

                IssuerSigningKey =
                    new SymmetricSecurityKey(jwtBytes),

                ValidAlgorithms =
                    new[] { SecurityAlgorithms.HmacSha256 },

                ClockSkew = TimeSpan.Zero,

                NameClaimType = ClaimTypes.Name,
                RoleClaimType = ClaimTypes.Role
            };

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var principal = context.Principal;

                string? id = principal?.FindFirstValue(
                    ClaimTypes.NameIdentifier);

                if (!int.TryParse(id, out int kullaniciId))
                {
                    context.Fail("Gecersiz oturum.");
                    return;
                }

                var db = context.HttpContext
                    .RequestServices
                    .GetRequiredService<YurtDestekDbContext>();

                var jwt = context.HttpContext
                    .RequestServices
                    .GetRequiredService<JwtService>();

                var kullanici = await db.Kullanicilar
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x =>
                        x.Id == kullaniciId);

                if (kullanici == null ||
                    !kullanici.AktifMi ||
                    !kullanici.HesapEtkinMi ||
                    principal?.FindFirstValue(
                        ClaimTypes.Role)
                            != kullanici.Rol.ToString() ||
                    principal?.FindFirstValue("oturum")
                            != jwt.OturumDamgasi(kullanici))
                {
                    context.Fail("Oturum gecersiz.");
                }
            }
        };
    });

// Varsayilan olarak tum API'ler giris gerektirir.

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy =
        new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .Build();
});

// Giris ve SMS isteklerini sinirla

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;

    options.AddPolicy("hesap", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey:
                context.Connection.RemoteIpAddress
                    ?.ToString() ?? "bilinmiyor",

            factory: _ =>
                new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 10,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                    AutoReplenishment = true
                }));
});

var app = builder.Build();

if(args.Contains("--yd-ogrenci-v4"))
{
    if(!app.Environment.IsDevelopment()) throw new InvalidOperationException("Sadece geliştirme ortamında çalışır.");
    await SunumOgrencisiV4.Ekle(app.Services);
    return;
}

if(args.Contains("--yd-sunum-v3") && app.Environment.IsDevelopment())
{
    await SunumV3.Hazirla(app.Services);
    return;
}
app.UseHttpsRedirection();

app.UseRouting();

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Gelistirme ortaminda baslangic verileri

if (app.Environment.IsDevelopment())
{
    await DatabaseSeeder.SeedAsync(app.Services);
}

app.Run();
