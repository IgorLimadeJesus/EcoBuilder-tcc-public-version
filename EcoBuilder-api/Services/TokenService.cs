using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using EcoBuilder_api.Objects.Models;
using EcoBuilder_api.Services.Interfaces;
using Microsoft.IdentityModel.Tokens;

namespace EcoBuilder_api.Services;

public class TokenService : ITokenService
{
    private readonly IConfiguration _configuration;

    public TokenService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public Task<string> GenerateToken(UserModel user)
    {
        var jwtKey = _configuration["Jwt:Key"]
                     ?? throw new InvalidOperationException("Jwt:Key not configured.");

        var issuer = _configuration["Jwt:Issuer"] ?? "EcoBuilder-api";
        var audience = _configuration["Jwt:Audience"] ?? "EcoBuilder-client";

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.email),
            new(JwtRegisteredClaimNames.Name, user.name),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(2),
            signingCredentials: credentials
        );

        var tokenValue = new JwtSecurityTokenHandler().WriteToken(token);
        return Task.FromResult(tokenValue);
    }
}