using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Template.Modules.Auth.Dtos;

namespace Template.Modules.Auth.Services;

public class AuthService : IAuthService
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly IConfiguration _config;

    public AuthService(UserManager<IdentityUser> userManager, IConfiguration config)
    {
        _userManager = userManager;
        _config = config;
    }

    public async Task<TokenResult?> LoginAsync(LoginDto dto)
    {
        var user = await _userManager.FindByNameAsync(dto.UserName);
        if (user == null) return null;

        var passwordValid = await _userManager.CheckPasswordAsync(user, dto.Password);
        if (!passwordValid) return null;

        var roles = await _userManager.GetRolesAsync(user);

        var key = _config.GetValue<string>("Jwt:Key") ?? throw new InvalidOperationException("Jwt:Key not configured");
        var issuer = _config.GetValue<string>("Jwt:Issuer") ?? "template";
        var audience = _config.GetValue<string>("Jwt:Audience") ?? "template_audience";
        var expiresMinutes = _config.GetValue<int?>("Jwt:ExpiresMinutes") ?? 60;

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id),
            new Claim(ClaimTypes.Name, user.UserName ?? string.Empty),
            new Claim(JwtRegisteredClaimNames.Sub, user.UserName ?? string.Empty)
        };
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));

        var keyBytes = Encoding.UTF8.GetBytes(key);
        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(expiresMinutes),
            Issuer = issuer,
            Audience = audience,
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(keyBytes), SecurityAlgorithms.HmacSha256Signature)
        };

        var handler = new JwtSecurityTokenHandler();
        var token = handler.CreateToken(tokenDescriptor);
        var tokenString = handler.WriteToken(token);

        // create refresh token and store it as a user authentication token
        var refreshExpiresMinutes = _config.GetValue<int?>("Jwt:RefreshExpiresMinutes") ?? (60 * 24 * 7); // 7 days default
        var refreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        var refreshExpiry = DateTime.UtcNow.AddMinutes(refreshExpiresMinutes);

        await _userManager.SetAuthenticationTokenAsync(user, "RefreshTokens", "RefreshToken", refreshToken);
        await _userManager.SetAuthenticationTokenAsync(user, "RefreshTokens", "RefreshTokenExpires", refreshExpiry.Ticks.ToString());

        return new TokenResult
        {
            Token = tokenString,
            ExpiresAt = tokenDescriptor.Expires ?? DateTime.UtcNow.AddMinutes(expiresMinutes),
            RefreshToken = refreshToken,
            RefreshExpiresAt = refreshExpiry
        };
    }

    public Task LogoutAsync(string userId)
    {
        return LogoutAndRevokeAsync(userId);
    }

    private async Task LogoutAndRevokeAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return;
        await _userManager.RemoveAuthenticationTokenAsync(user, "RefreshTokens", "RefreshToken");
        await _userManager.RemoveAuthenticationTokenAsync(user, "RefreshTokens", "RefreshTokenExpires");
    }

    public async Task<TokenResult?> RefreshAsync(RefreshRequest dto)
    {
        var user = await _userManager.FindByNameAsync(dto.UserName);
        if (user == null) return null;

        var stored = await _userManager.GetAuthenticationTokenAsync(user, "RefreshTokens", "RefreshToken");
        var expiresTicks = await _userManager.GetAuthenticationTokenAsync(user, "RefreshTokens", "RefreshTokenExpires");
        if (string.IsNullOrEmpty(stored) || stored != dto.RefreshToken) return null;

        if (!long.TryParse(expiresTicks ?? "0", out var ticks)) return null;
        var expires = new DateTime(ticks, DateTimeKind.Utc);
        if (DateTime.UtcNow > expires) return null;

        // valid — issue new JWT and rotate refresh token
        var roles = await _userManager.GetRolesAsync(user);

        var key = _config.GetValue<string>("Jwt:Key") ?? throw new InvalidOperationException("Jwt:Key not configured");
        var issuer = _config.GetValue<string>("Jwt:Issuer") ?? "template";
        var audience = _config.GetValue<string>("Jwt:Audience") ?? "template_audience";
        var expiresMinutes = _config.GetValue<int?>("Jwt:ExpiresMinutes") ?? 60;

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id),
            new Claim(ClaimTypes.Name, user.UserName ?? string.Empty),
            new Claim(JwtRegisteredClaimNames.Sub, user.UserName ?? string.Empty)
        };
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));

        var keyBytes = Encoding.UTF8.GetBytes(key);
        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(expiresMinutes),
            Issuer = issuer,
            Audience = audience,
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(keyBytes), SecurityAlgorithms.HmacSha256Signature)
        };

        var handler = new JwtSecurityTokenHandler();
        var token = handler.CreateToken(tokenDescriptor);
        var tokenString = handler.WriteToken(token);

        // rotate refresh token
        var refreshExpiresMinutes = _config.GetValue<int?>("Jwt:RefreshExpiresMinutes") ?? (60 * 24 * 7);
        var newRefresh = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        var refreshExpiry = DateTime.UtcNow.AddMinutes(refreshExpiresMinutes);

        await _userManager.SetAuthenticationTokenAsync(user, "RefreshTokens", "RefreshToken", newRefresh);
        await _userManager.SetAuthenticationTokenAsync(user, "RefreshTokens", "RefreshTokenExpires", refreshExpiry.Ticks.ToString());

        return new TokenResult
        {
            Token = tokenString,
            ExpiresAt = tokenDescriptor.Expires ?? DateTime.UtcNow.AddMinutes(expiresMinutes),
            RefreshToken = newRefresh,
            RefreshExpiresAt = refreshExpiry
        };
    }
}
