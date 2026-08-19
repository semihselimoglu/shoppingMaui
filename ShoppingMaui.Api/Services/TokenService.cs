using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using ShoppingMaui.Api.Data;

namespace ShoppingMaui.Api.Services;

public class TokenService
{
    private readonly IConfiguration _config;

    public TokenService(IConfiguration config) => _config = config;

    public string Create(UserEntity user, bool remember)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Secret(_config)));
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email)
        };
        if (user.IsAdmin)
            claims.Add(new Claim(ClaimTypes.Role, "admin"));
        if (user.IsCourier)
            claims.Add(new Claim(ClaimTypes.Role, "courier"));

        var token = new JwtSecurityToken(
            issuer: "MahalleMarket",
            audience: "MahalleMarket",
            claims: claims,
            expires: DateTime.UtcNow.AddDays(remember ? 30 : 2),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public static string Secret(IConfiguration config) =>
        config["Jwt:Key"] is { Length: >= 32 } key
            ? key
            : "mahalle-market-dev-signing-key-32ch";
}
