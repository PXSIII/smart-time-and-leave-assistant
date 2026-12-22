using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartTime.Api.Data;
using SmartTime.Api.Dtos;
using SmartTime.Api.Models;
using SmartTime.Api.Services;

namespace SmartTime.Api.Controllers;

/// <summary>PB-06 Approve or reject work hours (Manager). A manager only sees timesheets submitted to them.</summary>
[Route("api/approvals")]
[Authorize(Roles = Roles.Manager)]
public class ApprovalsController : ApiControllerBase
{
    private readonly AppDbContext _db;
    private readonly WorkTimeService _time;
    private readonly NotificationService _notify;

    public ApprovalsController(AppDbContext db, WorkTimeService time, NotificationService notify)
    {
        _db = db; _time = time; _notify = notify;
    }

    [HttpGet("pending")]
    public async Task<IActionResult> Pending()
    {
        var me = CurrentEmployeeId;
        if (me == null) return Error(403, "No employee record is linked to this account.");
        var list = await _db.Timesheets.Where(t => t.ManagerId == me && t.Status == TimesheetStatus.Submitted)
            .OrderBy(t => t.SubmittedAt)
            .Select(t => new
            {
                t.Id, employee = t.Employee!.FullName, employeeCode = t.Employee.EmployeeCode, t.WeekStart, t.SubmittedAt,
                logged = t.TotalHours, expected = t.ExpectedHours, difference = t.TotalHours - t.ExpectedHours
            }).ToListAsync();
        return Ok(list);
    }

    /// <summary>Recent decisions made by this manager.</summary>
    [HttpGet("history")]
    public async Task<IActionResult> History()
    {
        var me = CurrentEmployeeId;
        if (me == null) return Error(403, "No employee record is linked to this account.");
        var list = await _db.TimesheetApprovals.Where(a => a.ManagerId == me).OrderByDescending(a => a.DecidedAt).Take(50)
            .Join(_db.Timesheets, a => a.TimesheetId, t => t.Id, (a, t) => new
            {
                timesheetId = t.Id, employee = t.Employee!.FullName, t.WeekStart, a.Decision, a.Comment, a.DecidedAt, t.TotalHours
            }).ToListAsync();
        return Ok(list);
    }

    /// <summary>Direct reports (team members).</summary>
    [HttpGet("team")]
    public async Task<IActionResult> Team()
    {
        var me = CurrentEmployeeId;
        if (me == null) return Error(403, "No employee record is linked to this account.");
        return Ok(await _db.Employees.Where(e => e.ManagerId == me && e.Status == EmployeeStatus.Active).OrderBy(e => e.FullName)
            .Select(e => new { e.Id, e.EmployeeCode, e.FullName, jobRole = e.JobRole!.Title, department = e.Department!.Name })
            .ToListAsync());
    }

    /// <summary>Review Timesheet Details + Compare with Expected Hours.</summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var me = CurrentEmployeeId;
        var ts = await _db.Timesheets.Include(t => t.Employee).ThenInclude(e => e!.WorkSchedule)
            .Include(t => t.Entries).ThenInclude(e => e.Project)
            .Include(t => t.Approvals).ThenInclude(a => a.Manager)
            .FirstOrDefaultAsync(t => t.Id == id);
        // Not found if it was not submitted to this manager (no access to other teams' timesheets).
        if (ts == null || me == null || ts.ManagerId != me) return Error(404, "Timesheet not found.");

        var days = await _time.WeekAsync(ts.Employee!, ts.WeekStart);
        var entries = ts.Entries.Where(e => e.IsConfirmed).ToList(); // managers never see unconfirmed suggestions or raw activity
        return Ok(new
        {
            ts.Id, ts.WeekStart, ts.Status, ts.SubmittedAt,
            employee = new { ts.Employee.Id, ts.Employee.FullName, ts.Employee.EmployeeCode },
            days = days.Select(d =>
            {
                var logged = entries.Where(e => e.Date == d.Date).Sum(e => e.Hours);
                return new { d.Date, day = WorkTimeService.DayCode(d.Date.DayOfWeek), expected = d.Expected, logged, difference = logged - d.Expected, d.HolidayName };
            }),
            totals = new { expected = days.Sum(d => d.Expected), logged = entries.Sum(e => e.Hours), difference = entries.Sum(e => e.Hours) - days.Sum(d => d.Expected) },
            byProject = entries.GroupBy(e => e.Project!.Code + " " + e.Project.Name).Select(g => new { project = g.Key, hours = g.Sum(e => e.Hours) }),
            entries = entries.OrderBy(e => e.Date).Select(e => new { e.Id, project = e.Project!.Code + " " + e.Project.Name, e.Date, e.Hours, e.Description, e.Source }),
            decisions = ts.Approvals.OrderByDescending(a => a.DecidedAt).Select(a => new { a.Decision, a.Comment, a.DecidedAt, manager = a.Manager!.FullName })
        });
    }

    [HttpPost("{id:int}/approve")]
    public Task<IActionResult> Approve(int id, DecisionRequest req) => Decide(id, Decision.Approved, req.Comment);

    [HttpPost("{id:int}/reject")]
    public Task<IActionResult> Reject(int id, DecisionRequest req) => Decide(id, Decision.Rejected, req.Comment);

    private async Task<IActionResult> Decide(int id, Decision decision, string? comment)
    {
        if (decision == Decision.Rejected && Blank(comment)) return Error(400, "Comment is required when rejecting a timesheet.");
        var me = CurrentEmployeeId;
        var ts = await _db.Timesheets.Include(t => t.Employee).FirstOrDefaultAsync(t => t.Id == id);
        if (ts == null || me == null || ts.ManagerId != me) return Error(404, "Timesheet not found.");
        if (ts.Status != TimesheetStatus.Submitted) return Error(409, "This timesheet has already been decided.");

        await using var tx = await _db.Database.BeginTransactionAsync();
        ts.Status = decision == Decision.Approved ? TimesheetStatus.Approved : TimesheetStatus.Rejected;
        _db.TimesheetApprovals.Add(new TimesheetApproval
        {
            TimesheetId = ts.Id, ManagerId = me.Value, Decision = decision,
            Comment = Blank(comment) ? null : comment!.Trim()
        });
        var week = ts.WeekStart.ToString("dd MMM yyyy");
        _notify.ToUser(ts.Employee!.UserId, decision == Decision.Approved
            ? $"Your timesheet for the week of {week} was approved{(Blank(comment) ? "." : ": " + comment!.Trim())}"
            : $"Your timesheet for the week of {week} was rejected: {comment!.Trim()}. Please correct and resubmit.", "/timesheet?week=" + ts.WeekStart.ToString("yyyy-MM-dd"));
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return Ok(new
        {
            status = ts.Status,
            message = decision == Decision.Approved ? "Timesheet approved and locked." : "Timesheet rejected and returned to the employee."
        });
    }
}
