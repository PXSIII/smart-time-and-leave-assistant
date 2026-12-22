using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartTime.Api.Data;
using SmartTime.Api.Dtos;
using SmartTime.Api.Models;
using SmartTime.Api.Services;

namespace SmartTime.Api.Controllers;

/// <summary>PB-05 Record and submit weekly work hours (Employee).</summary>
[Route("api/timesheets")]
[Authorize(Roles = Roles.Employee)]
public class TimesheetsController : ApiControllerBase
{
    private readonly AppDbContext _db;
    private readonly WorkTimeService _time;
    private readonly NotificationService _notify;

    public TimesheetsController(AppDbContext db, WorkTimeService time, NotificationService notify)
    {
        _db = db; _time = time; _notify = notify;
    }

    private async Task<Employee?> Me()
    {
        var eid = CurrentEmployeeId;
        if (eid == null) return null;
        return await _db.Employees.Include(e => e.WorkSchedule).Include(e => e.EmploymentType)
            .FirstOrDefaultAsync(e => e.Id == eid && e.Status == EmployeeStatus.Active);
    }

    /// <summary>Opens (or creates) the timesheet for a week. weekStart can be any date; it is moved to Monday.</summary>
    [HttpGet("week")]
    public async Task<IActionResult> Week([FromQuery] DateOnly? weekStart)
    {
        var me = await Me();
        if (me == null) return Error(403, "No active employee record is linked to this account.");
        var monday = WorkTimeService.MondayOf(weekStart ?? DateOnly.FromDateTime(DateTime.Today));
        if (monday.AddDays(6) < me.JoinDate) return Error(400, "This week is before your start date.");
        var thisMonday = WorkTimeService.MondayOf(DateOnly.FromDateTime(DateTime.Today));
        if (monday > thisMonday.AddDays(7)) return Error(400, "You can only open timesheets up to next week.");

        var ts = await _db.Timesheets.Include(t => t.Entries).FirstOrDefaultAsync(t => t.EmployeeId == me.Id && t.WeekStart == monday);
        if (ts == null)
        {
            ts = new Timesheet { EmployeeId = me.Id, WeekStart = monday };
            _db.Timesheets.Add(ts);
            await _db.SaveChangesAsync();
        }

        // Suggested entries: generated once per week (only for past/current weeks) from connected tools.
        if (ts.Status == TimesheetStatus.Draft && !ts.SuggestionsGenerated && monday <= thisMonday
            && (me.CalendarConnected || me.JiraConnected || me.GitConnected))
        {
            await GenerateSuggestions(me, ts);
        }

        return Ok(await BuildView(me, ts.Id));
    }

    /// <summary>Converts demo Calendar / Jira / Git activity into UNCONFIRMED entries. Only active projects are used.</summary>
    private async Task GenerateSuggestions(Employee me, Timesheet ts)
    {
        var end = ts.WeekStart.AddDays(6);
        var sources = new List<EntrySource>();
        if (me.CalendarConnected) sources.Add(EntrySource.Calendar);
        if (me.JiraConnected) sources.Add(EntrySource.Jira);
        if (me.GitConnected) sources.Add(EntrySource.Git);

        var activity = await _db.WorkActivities
            .Where(a => a.EmployeeId == me.Id && a.Date >= ts.WeekStart && a.Date <= end && sources.Contains(a.Source) && a.ProjectId != null)
            .ToListAsync();
        var active = await ActiveAssignments(me.Id, ts.WeekStart, end);

        foreach (var a in activity)
        {
            // Not enough information or no access to the project → no suggestion.
            if (!active.Any(x => x.ProjectId == a.ProjectId && x.StartDate <= a.Date && x.EndDate >= a.Date)) continue;
            if (a.Hours <= 0 || a.Hours > 24) continue;
            ts.Entries.Add(new TimesheetEntry
            {
                ProjectId = a.ProjectId!.Value, Date = a.Date, Hours = a.Hours, Description = a.Description,
                Source = a.Source, IsConfirmed = false
            });
        }
        ts.SuggestionsGenerated = true;
        await _db.SaveChangesAsync();
    }

    private record TaskOption(int Id, string Name);
    private record ProjectOption(int Id, string Code, string Name, DateOnly? StartDate, DateOnly? EndDate, bool IsInternal, List<TaskOption> Tasks);

    private static List<ProjectOption> ProjectOptions(List<ProjectAssignment> active, Project? internalItem)
    {
        var list = active.GroupBy(a => a.ProjectId).Select(g => g.First()).Select(a => new ProjectOption(
            a.ProjectId, a.Project!.Code, a.Project.Name, a.StartDate, a.EndDate, false,
            a.Project.Tasks.OrderBy(t => t.Id).Select(t => new TaskOption(t.Id, t.Name)).ToList())).ToList();
        if (internalItem != null)
            list.Add(new ProjectOption(internalItem.Id, internalItem.Code, internalItem.Name, null, null, true,
                internalItem.Tasks.OrderBy(t => t.Id).Select(t => new TaskOption(t.Id, t.Name)).ToList()));
        return list;
    }

    private Task<Project?> Internal() =>
        _db.Projects.Include(p => p.Tasks).FirstOrDefaultAsync(p => p.Code == InternalProject.Code);

    private Task<List<ProjectAssignment>> ActiveAssignments(int employeeId, DateOnly from, DateOnly to) =>
        _db.ProjectAssignments.Include(a => a.Project).ThenInclude(p => p!.Tasks)
            .Where(a => a.EmployeeId == employeeId && a.AccessStatus == AccessStatus.Active && a.StartDate <= to && a.EndDate >= from)
            .ToListAsync();

    private async Task<object> BuildView(Employee me, int timesheetId)
    {
        var ts = await _db.Timesheets.Include(t => t.Entries).ThenInclude(e => e.Project)
            .Include(t => t.Approvals).ThenInclude(a => a.Manager)
            .FirstAsync(t => t.Id == timesheetId);
        var days = await _time.WeekAsync(me, ts.WeekStart);
        var active = await ActiveAssignments(me.Id, ts.WeekStart, ts.WeekStart.AddDays(6));
        var internalItem = await Internal();
        var confirmed = ts.Entries.Where(e => e.IsConfirmed).ToList();
        var last = ts.Approvals.OrderByDescending(a => a.DecidedAt).FirstOrDefault();

        // Projects the employee is waiting for (shown as information only)
        var waiting = await _db.ProjectAssignments.Where(a => a.EmployeeId == me.Id && a.AccessStatus == AccessStatus.PendingAccess)
            .Select(a => a.Project!.Code + " " + a.Project.Name).ToListAsync();

        return new
        {
            ts.Id, ts.WeekStart, weekEnd = ts.WeekStart.AddDays(6), ts.Status, ts.SubmittedAt,
            canEdit = ts.Status == TimesheetStatus.Draft || ts.Status == TimesheetStatus.Rejected,
            days = days.Select(d => new
            {
                d.Date, day = WorkTimeService.DayCode(d.Date.DayOfWeek), d.Expected, d.IsHoliday, d.HolidayName, d.IsWorkingDay,
                logged = confirmed.Where(e => e.Date == d.Date).Sum(e => e.Hours)
            }),
            totals = new { expected = days.Sum(d => d.Expected), logged = confirmed.Sum(e => e.Hours) },
            entries = ts.Entries.OrderBy(e => e.Date).ThenBy(e => e.Id).Select(e => new
            {
                e.Id, e.ProjectId, project = e.Project!.Code + " " + e.Project.Name, e.TaskId, e.Date, e.Hours,
                e.Description, e.Source, e.IsConfirmed
            }),
            // Projects with active access, plus the built-in internal item that everyone can use
            projects = ProjectOptions(active, internalItem),
            waitingForAccess = waiting,
            tools = new { me.CalendarConnected, me.JiraConnected, me.GitConnected },
            latestDecision = last == null ? null : new { last.Decision, last.Comment, last.DecidedAt, manager = last.Manager!.FullName }
        };
    }

    /// <summary>Saves the whole set of entries for a Draft or Rejected timesheet (manual, planned and reviewed suggestions).</summary>
    [HttpPut("{id:int}/entries")]
    public async Task<IActionResult> SaveEntries(int id, SaveEntriesRequest req)
    {
        var me = await Me();
        if (me == null) return Error(403, "No active employee record is linked to this account.");
        var ts = await _db.Timesheets.Include(t => t.Entries).FirstOrDefaultAsync(t => t.Id == id && t.EmployeeId == me.Id);
        if (ts == null) return Error(404, "Timesheet not found.");
        if (ts.Status != TimesheetStatus.Draft && ts.Status != TimesheetStatus.Rejected)
            return Error(409, "This timesheet has been submitted and can no longer be edited.");

        var entries = req.Entries ?? new List<EntryInput>();
        var end = ts.WeekStart.AddDays(6);
        var active = await ActiveAssignments(me.Id, ts.WeekStart, end);
        var internalItem = await Internal();

        foreach (var e in entries)
        {
            if (e.Date < ts.WeekStart || e.Date > end) return Error(400, $"{e.Date:yyyy-MM-dd} is not in this week.");
            if (e.Date < me.JoinDate) return Error(400, $"{e.Date:yyyy-MM-dd} is before your start date.");
            if (e.Hours <= 0) return Error(400, "Hours must be greater than 0.");
            if (e.Hours > 24) return Error(400, "Hours for one entry cannot be more than 24.");
            if (decimal.Round(e.Hours, 2) != e.Hours) return Error(400, "Use at most 2 decimal places for hours.");
            if (internalItem != null && e.ProjectId == internalItem.Id)
            {
                // Internal / non-project work: open to every employee, no assignment or IT access needed
                if (e.TaskId != null && !internalItem.Tasks.Any(t => t.Id == e.TaskId)) return Error(400, "The selected task does not belong to the project.");
            }
            else
            {
                var a = active.FirstOrDefault(x => x.ProjectId == e.ProjectId && x.StartDate <= e.Date && x.EndDate >= e.Date);
                if (a == null) return Error(403, $"You don't have active access to project {e.ProjectId} on {e.Date:yyyy-MM-dd}.");
                if (e.TaskId != null && !a.Project!.Tasks.Any(t => t.Id == e.TaskId)) return Error(400, "The selected task does not belong to the project.");
            }
            if (e.Description?.Length > 500) return Error(400, "Descriptions can be at most 500 characters.");
        }
        foreach (var g in entries.Where(e => e.IsConfirmed).GroupBy(e => e.Date))
        {
            var sum = g.Sum(e => e.Hours);
            if (sum > 24) return Error(400, $"Total hours on {g.Key:ddd dd MMM} are more than 24.");
            if (sum > me.EmploymentType!.MaxHoursPerDay)
                return Error(400, $"Total hours on {g.Key:ddd dd MMM} ({sum}) are more than the daily maximum of {me.EmploymentType.MaxHoursPerDay} for your employment type.");
        }

        _db.TimesheetEntries.RemoveRange(ts.Entries);
        foreach (var e in entries)
        {
            _db.TimesheetEntries.Add(new TimesheetEntry
            {
                TimesheetId = ts.Id, ProjectId = e.ProjectId, TaskId = e.TaskId, Date = e.Date, Hours = e.Hours,
                Description = e.Description?.Trim(), Source = e.Source, IsConfirmed = e.IsConfirmed
            });
        }
        await _db.SaveChangesAsync();
        return Ok(await BuildView(me, ts.Id));
    }

    [HttpPost("{id:int}/submit")]
    public async Task<IActionResult> Submit(int id)
    {
        var me = await Me();
        if (me == null) return Error(403, "No active employee record is linked to this account.");
        var ts = await _db.Timesheets.Include(t => t.Entries).FirstOrDefaultAsync(t => t.Id == id && t.EmployeeId == me.Id);
        if (ts == null) return Error(404, "Timesheet not found.");
        if (ts.Status != TimesheetStatus.Draft && ts.Status != TimesheetStatus.Rejected)
            return Error(409, "This timesheet has already been submitted.");
        if (ts.Entries.Any(e => !e.IsConfirmed))
            return Error(400, "Review every suggested entry first: confirm, edit or remove it.");
        if (ts.Entries.Count == 0) return Error(400, "Add at least one entry before submitting.");
        // Leadership at the top has no manager: their timesheet is approved automatically. Anyone else needs a manager.
        var autoApprove = me.ManagerId == null && HasRole(Roles.Leadership);
        if (me.ManagerId == null && !autoApprove) return Error(400, "You don't have a reporting manager yet. Please contact HR.");

        var days = await _time.WeekAsync(me, ts.WeekStart);
        var expected = days.Sum(d => d.Expected);
        var logged = ts.Entries.Sum(e => e.Hours);
        if (logged < expected)
            return Error(422, $"Missing hours: you logged {logged} of {expected} expected hours ({expected - logged} missing). Please correct your timesheet.",
                new { missingHours = expected - logged, expected, logged });
        if (logged > expected && !me.EmploymentType!.OvertimeAllowed)
            return Error(422, $"You logged {logged} hours but your schedule expects {expected}, and overtime is not allowed for your employment type.",
                new { extraHours = logged - expected, expected, logged });

        await using var tx = await _db.Database.BeginTransactionAsync();
        ts.SubmittedAt = DateTime.UtcNow;
        ts.ExpectedHours = expected;
        ts.TotalHours = logged;
        if (autoApprove)
        {
            ts.Status = TimesheetStatus.Approved;
            ts.ManagerId = null;
            _db.TimesheetApprovals.Add(new TimesheetApproval
            {
                TimesheetId = ts.Id, ManagerId = me.Id, Decision = Decision.Approved,
                Comment = "Approved automatically: no reporting manager (leadership)."
            });
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return Ok(new { message = "Timesheet approved automatically because you have no reporting manager.", status = ts.Status });
        }
        ts.Status = TimesheetStatus.Submitted;
        ts.ManagerId = me.ManagerId;
        await _notify.ToEmployeeAsync(me.ManagerId!.Value,
            $"{me.FullName} submitted the timesheet for the week of {ts.WeekStart:dd MMM yyyy} ({logged} h).", $"/approvals/{ts.Id}");
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return Ok(new { message = "Timesheet submitted to your manager.", status = ts.Status });
    }

    /// <summary>History of the employee's timesheets with statuses.</summary>
    [HttpGet("mine")]
    public async Task<IActionResult> Mine()
    {
        var eid = CurrentEmployeeId;
        if (eid == null) return Error(403, "No employee record is linked to this account.");
        var list = await _db.Timesheets.Where(t => t.EmployeeId == eid).OrderByDescending(t => t.WeekStart)
            .Select(t => new
            {
                t.Id, t.WeekStart, t.Status, t.SubmittedAt,
                logged = t.Entries.Where(e => e.IsConfirmed).Sum(e => (decimal?)e.Hours) ?? 0,
                lastComment = t.Approvals.OrderByDescending(a => a.DecidedAt).Select(a => a.Comment).FirstOrDefault()
            }).ToListAsync();
        return Ok(list);
    }

    // ----- Connected work tools (privacy: the employee decides) -----

    [HttpGet("tools")]
    public async Task<IActionResult> GetTools()
    {
        var me = await Me();
        if (me == null) return Error(403, "No active employee record is linked to this account.");
        return Ok(new { me.CalendarConnected, me.JiraConnected, me.GitConnected });
    }

    [HttpPut("tools")]
    public async Task<IActionResult> SetTools(ToolsRequest req)
    {
        var me = await Me();
        if (me == null) return Error(403, "No active employee record is linked to this account.");
        me.CalendarConnected = req.CalendarConnected;
        me.JiraConnected = req.JiraConnected;
        me.GitConnected = req.GitConnected;
        await _db.SaveChangesAsync();
        return Ok(new { message = "Connected tools updated.", me.CalendarConnected, me.JiraConnected, me.GitConnected });
    }
}
