using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartTime.Api.Data;
using SmartTime.Api.Models;

namespace SmartTime.Api.Controllers;

[Route("api/notifications")]
[Authorize]
public class NotificationsController : ApiControllerBase
{
    private readonly AppDbContext _db;
    public NotificationsController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> List()
    {
        var uid = CurrentUserId;
        var items = await _db.Notifications.Where(n => n.UserId == uid).OrderByDescending(n => n.CreatedAt).Take(50).ToListAsync();
        return Ok(new { unread = items.Count(n => !n.IsRead), items });
    }

    [HttpPost("{id:int}/read")]
    public async Task<IActionResult> Read(int id)
    {
        var uid = CurrentUserId;
        var n = await _db.Notifications.FirstOrDefaultAsync(x => x.Id == id && x.UserId == uid);
        if (n == null) return Error(404, "Notification not found.");
        n.IsRead = true;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> ReadAll()
    {
        var uid = CurrentUserId;
        await _db.Notifications.Where(n => n.UserId == uid && !n.IsRead).ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
        return NoContent();
    }
}

/// <summary>Leadership: read-only organisation overview (detailed reporting comes in Sprint 2, PB-12).</summary>
[Route("api/overview")]
[Authorize(Roles = Roles.Leadership)]
public class OverviewController : ApiControllerBase
{
    private readonly AppDbContext _db;
    public OverviewController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var monthStart = new DateOnly(today.Year, today.Month, 1);

        var headcount = await _db.Employees.Where(e => e.Status == EmployeeStatus.Active)
            .GroupBy(e => e.Department!.Name).Select(g => new { department = g.Key, employees = g.Count() })
            .OrderBy(x => x.department).ToListAsync();

        var approved = _db.TimesheetEntries.Where(e => e.IsConfirmed && e.Date >= monthStart && e.Date <= today)
            .Join(_db.Timesheets.Where(t => t.Status == TimesheetStatus.Approved), e => e.TimesheetId, t => t.Id,
                (e, t) => new { e.Hours, e.Project!.IsBillable, department = t.Employee!.Department!.Name });

        var byDepartment = await approved.GroupBy(x => x.department)
            .Select(g => new { department = g.Key, hours = g.Sum(x => x.Hours) }).ToListAsync();
        var billable = await approved.Where(x => x.IsBillable).SumAsync(x => (decimal?)x.Hours) ?? 0;
        var nonBillable = await approved.Where(x => !x.IsBillable).SumAsync(x => (decimal?)x.Hours) ?? 0;

        var thisMonday = Services.WorkTimeService.MondayOf(today);
        var statusCounts = await _db.Timesheets.Where(t => t.WeekStart == thisMonday)
            .GroupBy(t => t.Status).Select(g => new { status = g.Key, count = g.Count() }).ToListAsync();

        return Ok(new
        {
            month = monthStart.ToString("MMMM yyyy"),
            headcount, approvedHoursByDepartment = byDepartment,
            billableHours = billable, nonBillableHours = nonBillable,
            utilisationPercent = billable + nonBillable == 0 ? 0 : Math.Round(billable * 100 / (billable + nonBillable), 1),
            thisWeekTimesheets = statusCounts
        });
    }
}
