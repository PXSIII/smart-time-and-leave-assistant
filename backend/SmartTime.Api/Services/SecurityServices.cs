using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using SmartTime.Api.Models;

namespace SmartTime.Api.Services;

public class PasswordService
{
    public string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password, workFactor: 11);

    public bool Verify(string password, string? hash) =>
        !string.IsNullOrEmpty(hash) && BCrypt.Net.BCrypt.Verify(password, hash);

    /// <summary>Returns an error message, or null when the password meets the rules.</summary>
    public string? Validate(string? password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
            return "Password must be at least 8 characters.";
        if (!Regex.IsMatch(password, "[A-Z]") || !Regex.IsMatch(password, "[a-z]") || !Regex.IsMatch(password, "[0-9]"))
            return "Password must contain an uppercase letter, a lowercase letter and a number.";
        return null;
    }

    /// <summary>Creates a random one-time token. Only the SHA-256 hash is stored in the database.</summary>
    public (string raw, string hash) NewOneTimeToken()
    {
        var raw = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace("+", "-").Replace("/", "_").TrimEnd('=');
        return (raw, HashToken(raw));
    }

    public string HashToken(string raw) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));
}

public class TokenService
{
    private readonly IConfiguration _cfg;
    public TokenService(IConfiguration cfg) => _cfg = cfg;

    public (string token, DateTime expiresAt) Create(User user, IEnumerable<string> roles, int? employeeId)
    {
        var jwt = _cfg.GetSection("Jwt");
        var expires = DateTime.UtcNow.AddMinutes(jwt.GetValue("ExpiryMinutes", 60));
        var claims = new List<Claim>
        {
            new("sub", user.Id.ToString()),
            new("uid", user.Id.ToString()),
            new("email", user.Email),
            new("sv", user.SessionVersion.ToString()),
            new("eid", employeeId?.ToString() ?? "")
        };
        claims.AddRange(roles.Select(r => new Claim("role", r)));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]!));
        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = expires,
            Issuer = jwt["Issuer"],
            Audience = jwt["Audience"],
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        };
        return (new JsonWebTokenHandler().CreateToken(descriptor), expires);
    }
}

/// <summary>
/// Development email sender: writes each email to the log and to SmartTime.Api/dev-emails/*.txt
/// so activation and password-reset links can be opened during a demo.
/// Replace with an SMTP implementation for production.
/// </summary>
public class EmailService
{
    private readonly ILogger<EmailService> _log;
    private readonly string _folder;

    public EmailService(ILogger<EmailService> log, IWebHostEnvironment env)
    {
        _log = log;
        _folder = Path.Combine(env.ContentRootPath, "dev-emails");
        Directory.CreateDirectory(_folder);
    }

    public void Send(string to, string subject, string body)
    {
        _log.LogInformation("EMAIL to {To}: {Subject}\n{Body}", to, subject, body);
        var file = Path.Combine(_folder, $"{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}-{Sanitize(to)}.txt");
        File.WriteAllText(file, $"To: {to}\nSubject: {subject}\n\n{body}\n");
    }

    private static string Sanitize(string s) => Regex.Replace(s, "[^a-zA-Z0-9@._-]", "_");
}
