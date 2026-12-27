using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Fiap.AutoRepair.Auth.Application.Commons;
using Fiap.AutoRepair.Auth.Application.Interfaces.Services;
using Fiap.AutoRepair.Auth.Domain.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace Fiap.AutoRepair.Auth.Infrastructure.Services;

internal sealed class JwtService(IConfiguration configuration) : IJwtService
{
    private const int DEFAULT_EXPIRATION_IN_MINUTES = 15;

    public string GenerateToken(Customer customer)
    {
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(configuration["Jwt:SecretKey"]!));

        var customerId = customer.Id.ToString();

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, customerId),
            new Claim(CustomerClaims.CustomerId, customerId),
            new Claim(CustomerClaims.RoleClaimType, CustomerClaims.Role)
        };

        var expiration = int.TryParse(configuration["Jwt:ExpirationInMinutes"], out var minutes)
            ? minutes
            : DEFAULT_EXPIRATION_IN_MINUTES;

        var token = new JwtSecurityToken(
            issuer: configuration["Jwt:Issuer"],
            audience: configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(expiration),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
