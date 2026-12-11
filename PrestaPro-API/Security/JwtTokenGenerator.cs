#nullable enable
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using PrestaPro.Models;

namespace PrestaPro.Security;

public class JwtTokenGenerator
{
    private readonly IConfiguration _configuration;

    public JwtTokenGenerator(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public string GenerateToken(int userId, string usuario, string rol = "Admin", string? sucursal = null, int? empresaId = null)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(ClaimTypes.Name, usuario),
            new("IdPrestamista", userId.ToString()),
            new(ClaimTypes.Role, string.IsNullOrWhiteSpace(rol) ? "Admin" : rol),
            new("Sucursal", sucursal ?? "Casa Central"),
            new("EmpresaId", (empresaId ?? userId).ToString())
        };

        var secretKey = Environment.GetEnvironmentVariable("JWT_KEY") 
            ?? _configuration["Jwt:Key"];

        if (string.IsNullOrWhiteSpace(secretKey))
        {
            throw new InvalidOperationException("La clave secreta JWT no está configurada.");
        }

        var issuer = _configuration["Jwt:Issuer"] ?? "PrestaPro";
        var audience = _configuration["Jwt:Audience"] ?? "PrestaProFront";

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(secretKey)
        );

        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        // Token de acceso con duración recomendada de 2 horas (ampliable mediante refresh tokens)
        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(2),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    /// <summary>
    /// Genera un refresh token aleatorio. En la base sólo se persiste su hash SHA-256; el valor plano
    /// se entrega una única vez al cliente.
    /// </summary>
    public (RefreshToken Entidad, string TokenPlano) GenerateRefreshToken(int prestamistaId)
    {
        var tokenPlano = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

        var entidad = new RefreshToken
        {
            PrestamistaId = prestamistaId,
            Token = PasswordHasher.HashToken(tokenPlano),
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            CreatedAt = DateTime.UtcNow
        };

        return (entidad, tokenPlano);
    }
}