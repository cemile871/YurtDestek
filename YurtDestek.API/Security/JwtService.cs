using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using YurtDestek.Core.Entities;

namespace YurtDestek.API.Security;

public class JwtService
{
    private readonly byte[] _anahtar;

    public const string Issuer = "YurtDestek.API";
    public const string Audience = "YurtDestek.Client";

    public JwtService(IConfiguration configuration)
    {
        string key = configuration["Jwt:Key"]
            ?? throw new InvalidOperationException(
                "JWT anahtari bulunamadi.");

        _anahtar = Convert.FromBase64String(key);

        if (_anahtar.Length < 32)
        {
            throw new InvalidOperationException(
                "JWT anahtari en az 32 bayt olmalidir.");
        }
    }

    public string OturumDamgasi(Kullanici kullanici)
    {
        string veri =
            $"{kullanici.Id}:{kullanici.SifreHash}";

        byte[] hash = HMACSHA256.HashData(
            _anahtar,
            Encoding.UTF8.GetBytes(veri));

        return Convert.ToBase64String(hash);
    }

    public string TokenUret(Kullanici kullanici)
    {
        var claims = new List<Claim>
        {
            new Claim(
                ClaimTypes.NameIdentifier,
                kullanici.Id.ToString()),

            new Claim(
                ClaimTypes.Name,
                kullanici.KullaniciAdi),

            new Claim(
                ClaimTypes.Role,
                kullanici.Rol.ToString()),

            new Claim(
                JwtRegisteredClaimNames.Jti,
                Guid.NewGuid().ToString()),

            new Claim(
                "oturum",
                OturumDamgasi(kullanici))
        };

        var key = new SymmetricSecurityKey(_anahtar);

        var credentials = new SigningCredentials(
            key,
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: Audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: DateTime.UtcNow.AddMinutes(60),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler()
            .WriteToken(token);
    }
}