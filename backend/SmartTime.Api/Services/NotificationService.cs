using Microsoft.EntityFrameworkCore;
using SmartTime.Api.Data;
using SmartTime.Api.Models;

namespace SmartTime.Api.Services;

/// <summary>In-app notifications. Adds rows to the context; the caller saves changes in its own transaction.</summary>
public class NotificationService
{
    private readonly AppDbContext _db;
    public NotificationService(AppDbContext db) => _db = db;

    public void ToUser(int userId, string message, string? link = null) =>
        _db.Notifications.Add(new Notification { UserId = userId, Message = message, Link = link });

    public async Task ToEmployeeAsync(int employeeId, string message, string? link = null)
    {
        var userId = await _db.Employees.Where(e => e.Id == employeeId).Select(e => (int?)e.UserId).FirstOrDefaultAsync();
        if (userId != null) ToUser(userId.Value, message, link);
    }

    public async Task ToRoleAsync(string role, string message, string? link = null)
    {
        var userIds = await _db.UserRoles.Where(r => r.Role == role && r.User!.IsActive).Select(r => r.UserId).ToListAsync();
        foreach (var id in userIds) ToUser(id, message, link);
    }
}
