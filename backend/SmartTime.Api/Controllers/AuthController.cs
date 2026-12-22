using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartTime.Api.Data;
using SmartTime.Api.Dtos;
using SmartTime.Api.Models;
using SmartTime.Api.Services;

namespace SmartTime.Api.Controllers;

/// <summary>PB-01 Login: login, logout, forgot / reset password, current user.</summary>
[Route("api/auth")]
public class AuthController : ApiControllerBase
{
    private readonly AppDbContext _db;
    private readonly PasswordService _pw;
    private readonly TokenService _tokens;
    private readonly EmailService _email;
    private readonly IConfiguration _cfg;

    public AuthController(AppDbContext db, PasswordService pw, TokenService tokens, EmailService email, IConfiguration cfg)
    {
        _db = db; _pw = pw; _tokens = tokens; _email = email; _cfg = cfg;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginRequest req)
    {
        if (Blank(req.Email) || Blank(req.Password))
            return Error(400, "Email and password are required.");

        var email = req.Email!.Trim().ToLowerInvariant();
        var user = await _db.Users.Include(u => u.Roles).Include(u => u.Employee)
            .FirstOrDefaultAsync(u => u.Email == email);

        // Same generic message for every failure, so attackers can't tell which part was wrong.
        if (user == null || !user.IsActive || !_pw.Verify(req.Password!, user.PasswordHash))
            return Error(401, "Invalid email or password.");

        user.LastLoginAt = DateTime.UtcNow;
        _db.LoginRecords.Add(new LoginRecord { UserId = user.Id });
        await _db.SaveChangesAsync();

        var roles = user.Roles.Select(r => r.Role).ToList();
        var (token, expiresAt) = _tokens.Create(user, roles, user.Employee?.Id);
        return Ok(new { token, expiresAt, user = Profile(user, roles) });
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        var user = await _db.Users.FindAsync(CurrentUserId);
        if (user != null)
        {
            user.SessionVersion++; // invalidates every token issued before now
            await _db.SaveChangesAsync();
        }
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me()
    {
        var user = await _db.Users.Include(u => u.Roles).Include(u => u.Employee)
            .FirstAsync(u => u.Id == CurrentUserId);
        return Ok(Profile(user, user.Roles.Select(r => r.Role).ToList()));
    }

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest req)
    {
        const string generic = "If an account exists for this email, a reset link has been sent.";
        if (Blank(req.Email)) return Error(400, "Email is required.");

        var email = req.Email!.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email && u.IsActive);
        if (user != null)
        {
            var (raw, hash) = _pw.NewOneTimeToken();
            user.ResetTokenHash = hash;
            user.ResetTokenExpiresAt = DateTime.UtcNow.AddMinutes(30);
            await _db.SaveChangesAsync();
            var link = $"{_cfg["FrontendUrl"]}/reset-password?token={raw}";
            _email.Send(user.Email, "Reset your Smart Time password",
                $"We received a request to reset your password.\n\nOpen this link within 30 minutes:\n{link}\n\nIf you didn't ask for this, ignore this email.");
        }
        return Ok(new { message = generic });
    }

    /// <summary>Used both for password reset and for first-time account activation.</summary>
    [HttpPost("reset-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest req)
    {
        if (Blank(req.Token)) return Error(400, "The reset link is invalid.");
        if (req.NewPassword != req.ConfirmPassword) return Error(400, "Passwords do not match.");
        var rule = _pw.Validate(req.NewPassword);
        if (rule != null) return Error(400, rule);

        var hash = _pw.HashToken(req.Token!);
        var user = await _db.Users.FirstOrDefaultAsync(u => u.ResetTokenHash == hash);
        if (user == null || user.ResetTokenExpiresAt == null || user.ResetTokenExpiresAt < DateTime.UtcNow || !user.IsActive)
            return Error(400, "The reset link is invalid or has expired. Please request a new one.");

        user.PasswordHash = _pw.Hash(req.NewPassword!);
        user.ResetTokenHash = null;
        user.ResetTokenExpiresAt = null;
        user.SessionVersion++; // log out other sessions
        await _db.SaveChangesAsync();
        return Ok(new { message = "Password saved. You can now log in with your new password." });
    }

    private static object Profile(User u, List<string> roles) => new
    {
        id = u.Id,
        email = u.Email,
        name = u.Employee?.FullName ?? u.Email,
        employeeId = u.Employee?.Id,
        roles
    };
}
