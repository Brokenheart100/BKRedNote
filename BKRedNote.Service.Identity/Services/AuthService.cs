using BKRedNote.Service.Identity.Data;
using BKRedNote.Service.Identity.Entities;
using BKRedNote.Service.Identity.Models;
using BKRedNote.Shared.Models;
using IdGen;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace BKRedNote.Service.Identity.Services;
public class AuthService
{
    private readonly IdentityDbContext _db;
    private readonly IIdGenerator<long> _idGenerator;
    private readonly IDistributedCache _cache; // Redis
    private readonly IConfiguration _config;

    public AuthService(IdentityDbContext db, IIdGenerator<long> idGenerator, IDistributedCache cache, IConfiguration config)
    {
        _db = db;
        _cache = cache;
        _config = config;
        _idGenerator = idGenerator;
    }

    public async Task<Result<long>> RegisterAsync(RegisterRequest req)
    {
        if (await _db.Users.AnyAsync(u => u.Mobile == req.Mobile))
            return Result<long>.Failure("手机号已存在");

        var user = new User
        {
            Id = _idGenerator.CreateId(),
            Mobile = req.Mobile,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password)
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        return Result<long>.Success(user.Id);
    }

    public async Task<Result<AuthResponse>> LoginAsync(LoginRequest req)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Mobile == req.Mobile);
        if (user == null || !BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash))
            return Result<AuthResponse>.Failure("用户名或密码错误");

        return await GenerateTokensAsync(user.Id);
    }

    // 生成双 Token
    private async Task<Result<AuthResponse>> GenerateTokensAsync(long userId)
    {
        // 1. 生成 AccessToken (JWT, 短效 15分钟)
        var claims = new[] { new Claim(ClaimTypes.NameIdentifier, userId.ToString()) };
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(15),
            SigningCredentials = creds,
            Issuer = _config["Jwt:Issuer"],
            Audience = _config["Jwt:Audience"]
        };
        var tokenHandler = new JwtSecurityTokenHandler();
        var accessToken = tokenHandler.WriteToken(tokenHandler.CreateToken(tokenDescriptor));

        // 2. 生成 RefreshToken (随机字符串, 长效 7天)
        var refreshToken = Guid.NewGuid().ToString("N");

        // 3. 存入 Redis (Key: refreshToken, Value: userId)
        await _cache.SetStringAsync(
            $"auth:refresh_token:{refreshToken}",
            userId.ToString(),
            new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(7) }
        );

        return Result<AuthResponse>.Success(new AuthResponse(accessToken, refreshToken, 15 * 60));
    }
}