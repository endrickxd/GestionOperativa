using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using GestionOperativa.Application.Common.Interfaces;
using GestionOperativa.Domain.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace GestionOperativa.Infrastructure.Services;

public class JwtTokenService : IJwtTokenService
{
    private readonly string _key;
    private readonly string _issuer;
    private readonly string _audience;
    private readonly int _minutos;

    public JwtTokenService(IConfiguration config)
    {
        _key = config["Jwt:Key"] ?? "";
        if (_key.Length < 32)
            throw new InvalidOperationException(
                "Falta la configuración 'Jwt:Key' (mínimo 32 caracteres). " +
                "En desarrollo está en appsettings.Development.json; en producción usa variables de entorno o User Secrets.");

        _issuer = config["Jwt:Issuer"] ?? "GestionOperativa.Api";
        _audience = config["Jwt:Audience"] ?? "GestionOperativa.Web";
        _minutos = int.TryParse(config["Jwt:ExpirationMinutes"], out var m) && m > 0 ? m : 60;
    }

    public (string Token, DateTime ExpiraEn) Generar(Usuario usuario)
    {
        var claims = new List<Claim>
        {
            new("sub", usuario.Id.ToString()),
            new("email", usuario.Email),
            new("name", usuario.NombreCompleto),
            new("role", usuario.Rol.ToString())
        };

        var credenciales = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_key)),
            SecurityAlgorithms.HmacSha256);

        var expira = DateTime.UtcNow.AddMinutes(_minutos);

        var token = new JwtSecurityToken(
            issuer: _issuer,
            audience: _audience,
            claims: claims,
            expires: expira,
            signingCredentials: credenciales);

        return (new JwtSecurityTokenHandler().WriteToken(token), expira);
    }
}
