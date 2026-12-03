using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using TournamentApi.Data;
using TournamentApi.DTOs;
using TournamentApi.Models;
namespace TournamentApi.Controllers;
[ApiController]
public class AuthController(TournamentDbContext db, IConfiguration config) : ControllerBase
{
    [HttpPost("/register")]
    public async Task<IActionResult> Register(RegisterDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.FirstName) || string.IsNullOrWhiteSpace(dto.LastName) || string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.Password))
            return BadRequest("Wszystkie pola są wymagane.");
        var email = dto.Email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.Email == email)) return Conflict("Użytkownik już istnieje.");
        var user = new User { FirstName = dto.FirstName.Trim(), LastName = dto.LastName.Trim(), Email = email, PasswordHash = Hash(dto.Password) };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return StatusCode(201, new { user.Id, user.FirstName, user.LastName, user.Email });
    }
    [HttpPost("/login")]
    public async Task<IActionResult> Login(LoginDto dto)
    {
        var email = (dto.Email ?? "").Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user is null || !Verify(dto.Password ?? "", user.PasswordHash)) return Unauthorized();
        var claims = new[] { new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(ClaimTypes.Email, user.Email) };
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));
        var token = new JwtSecurityToken(config["Jwt:Issuer"], config["Jwt:Audience"], claims, expires: DateTime.UtcNow.AddHours(12), signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return Ok(new JwtSecurityTokenHandler().WriteToken(token));
    }
    private static string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 120000, HashAlgorithmName.SHA256, 32);
        return Convert.ToBase64String(salt) + "." + Convert.ToBase64String(hash);
    }
    private static bool Verify(string password, string stored)
    {
        try {
            var p = stored.Split('.');
            var salt = Convert.FromBase64String(p[0]);
            var expected = Convert.FromBase64String(p[1]);
            var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, 120000, HashAlgorithmName.SHA256, 32);
            return CryptographicOperations.FixedTimeEquals(expected, actual);
        } catch { return false; }
    }
}