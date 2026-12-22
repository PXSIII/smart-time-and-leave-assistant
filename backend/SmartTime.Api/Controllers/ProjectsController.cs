using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartTime.Api.Data;
using SmartTime.Api.Dtos;
using SmartTime.Api.Models;
using SmartTime.Api.Services;

namespace SmartTime.Api.Controllers;

/// <summary>PB-04 Create projects and assign staff (Project Manager). HR Admin can view all projects.</summary>
[Route("api/projects")]
[Authorize(Roles = Roles.ProjectManager + "," + Roles.HRAdmin)]
public class ProjectsController : ApiControllerBase
{
    private readonly AppDbContext _db;
    private readonly NotificationService _notify;

    public ProjectsController(AppDbContext db, NotificationService notify) { _db = db; _notify = notify; }

    /// <summary>PMs see the projects they created; HR sees all.</summary>
    private IQueryable<Project> Visible()
    {
        var projects = _db.Projects.Where(p => p.Code != InternalProject.Code); // built-in item is not a real project
        if (HasRole(Roles.HRAdmin)) return projects;
        var uid = CurrentUserId;
        return projects.Where(p => p.CreatedByUserId == uid);
    }

    private async Task<Project?> OwnedProject(int id)
    {
        var uid = CurrentUserId;
        return await _db.Projects.Include(p => p.Tasks).FirstOrDefaultAsync(p => p.Id == id && p.CreatedByUserId == uid && p.Code != InternalProject.Code);
    }

    [HttpGet]
    public async Task<IActionResult> List()
    {
        var list = await Visible().OrderByDescending(p => p.CreatedAt).Select(p => new
        {
            p.Id, p.Code, p.Name, p.Client, p.IsBillable, p.StartDate, p.EndDate, p.Status,
            plannedHours = p.Tasks.Sum(t => (decimal?)t.PlannedHours) ?? 0,
            members = p.Assignments.Count(a => a.AccessStatus == AccessStatus.Active),
            pending = p.Assignments.Count(a => a.AccessStatus == AccessStatus.PendingAccess)
        }).ToListAsync();
        return Ok(list);
    }

    [HttpPost]
    [Authorize(Roles = Roles.ProjectManager)]
    public async Task<IActionResult> Create(ProjectRequest req)
    {
        var err = Validate(req);
        if (err != null) return Error(400, err);
        var code = req.Code!.Trim().ToUpperInvariant();
        if (code == InternalProject.Code || await _db.Projects.AnyAsync(p => p.Code == code)) return Error(409, $"Project code {code} is already in use.");
        var p = new Project
        {
            Code = code, Name = req.Name!.Trim(), Description = req.Description?.Trim(), Client = req.Client?.Trim(),
            IsBillable = req.IsBillable, StartDate = req.StartDate, EndDate = req.EndDate, Status = req.Status,
            CreatedByUserId = CurrentUserId
        };
        _db.Projects.Add(p);
        await _db.SaveChangesAsync();
        return Ok(new { p.Id, p.Code, p.Name, message = "Project saved." });
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.ProjectManager)]
    public async Task<IActionResult> Update(int id, ProjectRequest req)
    {
        var p = await OwnedProject(id);
        if (p == null) return Error(404, "Project not found.");
        var err = Validate(req);
        if (err != null) return Error(400, err);
        var code = req.Code!.Trim().ToUpperInvariant();
        if (await _db.Projects.AnyAsync(x => x.Id != id && x.Code == code)) return Error(409, $"Project code {code} is already in use.");
        p.Code = code; p.Name = req.Name!.Trim(); p.Description = req.Description?.Trim(); p.Client = req.Client?.Trim();
        p.IsBillable = req.IsBillable; p.StartDate = req.StartDate; p.EndDate = req.EndDate; p.Status = req.Status;
        await _db.SaveChangesAsync();
        return Ok(new { message = "Project updated." });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var p = await Visible().Include(x => x.Tasks).FirstOrDefaultAsync(x => x.Id == id);
        if (p == null) return Error(404, "Project not found.");

        var team = await _db.ProjectAssignments.Where(a => a.ProjectId == id && a.AccessStatus != AccessStatus.Removed)
            .Include(a => a.Employee).ThenInclude(e => e!.JobRole)
            .OrderBy(a => a.Employee!.FullName)
            .Select(a => new
            {
                a.Id, a.EmployeeId, employee = a.Employee!.FullName, jobRole = a.Employee.JobRole!.Title,
                a.AllocationPercent, a.StartDate, a.EndDate, a.AccessStatus, a.RejectionReason, a.RequestedAt, a.ReviewedAt
            }).ToListAsync();

        var approvedHours = await _db.TimesheetEntries
            .Where(en => en.ProjectId == id && en.IsConfirmed)
            .Join(_db.Timesheets.Where(t => t.Status == TimesheetStatus.Approved), en => en.TimesheetId, t => t.Id, (en, t) => en.Hours)
            .SumAsync(h => (decimal?)h) ?? 0;

        return Ok(new
        {
            p.Id, p.Code, p.Name, p.Description, p.Client, p.IsBillable, p.StartDate, p.EndDate, p.Status,
            canEdit = p.CreatedByUserId == CurrentUserId && HasRole(Roles.ProjectManager),
            tasks = p.Tasks.OrderBy(t => t.Id).Select(t => new { t.Id, t.Name, t.PlannedHours }),
            plannedHours = p.Tasks.Sum(t => t.PlannedHours),
            approvedHours,
            team
        });
    }

    // ----- Tasks with planned hours -----

    [HttpPost("{id:int}/tasks")]
    [Authorize(Roles = Roles.ProjectManager)]
    public async Task<IActionResult> AddTask(int id, TaskRequest req)
    {
        var p = await OwnedProject(id);
        if (p == null) return Error(404, "Project not found.");
        if (Blank(req.Name)) return Error(400, "Task name is required.");
        if (req.PlannedHours <= 0) return Error(400, "Planned hours must be greater than 0.");
        var t = new ProjectTask { ProjectId = id, Name = req.Name!.Trim(), PlannedHours = req.PlannedHours };
        _db.ProjectTasks.Add(t);
        await _db.SaveChangesAsync();
        return Ok(new { t.Id, t.Name, t.PlannedHours, projectPlannedHours = p.Tasks.Sum(x => x.PlannedHours) });
    }

    [HttpPut("{id:int}/tasks/{taskId:int}")]
    [Authorize(Roles = Roles.ProjectManager)]
    public async Task<IActionResult> UpdateTask(int id, int taskId, TaskRequest req)
    {
        var p = await OwnedProject(id);
        var t = p?.Tasks.FirstOrDefault(x => x.Id == taskId);
        if (t == null) return Error(404, "Task not found.");
        if (Blank(req.Name)) return Error(400, "Task name is required.");
        if (req.PlannedHours <= 0) return Error(400, "Planned hours must be greater than 0.");
        t.Name = req.Name!.Trim(); t.PlannedHours = req.PlannedHours;
        await _db.SaveChangesAsync();
        return Ok(new { t.Id, t.Name, t.PlannedHours });
    }

    // ----- Assign staff -----

    /// <summary>Search Employee + Show Current Allocation.</summary>
    [HttpGet("employee-search")]
    [Authorize(Roles = Roles.ProjectManager)]
    public async Task<IActionResult> SearchEmployees([FromQuery] string? q)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var query = _db.Employees.Where(e => e.Status == EmployeeStatus.Active);
        if (!Blank(q))
        {
            var term = $"%{q!.Trim()}%";
            query = query.Where(e => EF.Functions.ILike(e.FullName, term) || EF.Functions.ILike(e.EmployeeCode, term) || EF.Functions.ILike(e.Email, term));
        }
        var list = await query.OrderBy(e => e.FullName).Take(25).Select(e => new
        {
            e.Id, e.EmployeeCode, e.FullName, jobRole = e.JobRole!.Title, department = e.Department!.Name,
            currentAllocation = _db.ProjectAssignments
                .Where(a => a.EmployeeId == e.Id && (a.AccessStatus == AccessStatus.Active || a.AccessStatus == AccessStatus.PendingAccess)
                            && a.StartDate <= today && a.EndDate >= today)
                .Sum(a => (int?)a.AllocationPercent) ?? 0
        }).ToListAsync();
        return Ok(list);
    }

    [HttpPost("{id:int}/assignments")]
    [Authorize(Roles = Roles.ProjectManager)]
    public async Task<IActionResult> Assign(int id, AssignmentRequest req)
    {
        var p = await OwnedProject(id);
        if (p == null) return Error(404, "Project not found.");
        var emp = await _db.Employees.FindAsync(req.EmployeeId);
        if (emp == null || emp.Status != EmployeeStatus.Active) return Error(400, "Select an active employee.");
        var err = ValidateAssignment(p, req);
        if (err != null) return Error(400, err);
        if (await _db.ProjectAssignments.AnyAsync(a => a.ProjectId == id && a.EmployeeId == req.EmployeeId && a.AccessStatus != AccessStatus.Removed))
            return Error(409, $"{emp.FullName} is already on this project.");

        var over = await OverAllocation(req.EmployeeId, null, req);
        if (over != null && !req.ConfirmOverAllocation)
            return Error(409, $"Over-allocation warning: {emp.FullName} would be at {over}% for these dates.", new { overAllocation = true, total = over });

        var a = new ProjectAssignment
        {
            ProjectId = id, EmployeeId = req.EmployeeId, AllocationPercent = req.AllocationPercent,
            StartDate = req.StartDate, EndDate = req.EndDate, AccessStatus = AccessStatus.PendingAccess,
            RequestedByUserId = CurrentUserId
        };
        _db.ProjectAssignments.Add(a);
        await _notify.ToRoleAsync(Roles.ITAdmin, $"New project access request: {emp.FullName} → {p.Code} {p.Name}", "/it/access-requests");
        await _db.SaveChangesAsync();
        return Ok(new { a.Id, a.AccessStatus, message = "Assignment saved – waiting for IT access approval." });
    }

    /// <summary>Change allocation/dates. A rejected assignment is resubmitted to IT (back to Pending Access).</summary>
    [HttpPut("{id:int}/assignments/{assignmentId:int}")]
    [Authorize(Roles = Roles.ProjectManager)]
    public async Task<IActionResult> UpdateAssignment(int id, int assignmentId, AssignmentRequest req)
    {
        var p = await OwnedProject(id);
        if (p == null) return Error(404, "Project not found.");
        var a = await _db.ProjectAssignments.Include(x => x.Employee).FirstOrDefaultAsync(x => x.Id == assignmentId && x.ProjectId == id);
        if (a == null || a.AccessStatus == AccessStatus.Removed) return Error(404, "Assignment not found.");
        var err = ValidateAssignment(p, req with { EmployeeId = a.EmployeeId });
        if (err != null) return Error(400, err);
        if (a.Employee!.Status != EmployeeStatus.Active) return Error(400, "This employee is no longer active.");

        var over = await OverAllocation(a.EmployeeId, a.Id, req);
        if (over != null && !req.ConfirmOverAllocation)
            return Error(409, $"Over-allocation warning: {a.Employee.FullName} would be at {over}% for these dates.", new { overAllocation = true, total = over });

        a.AllocationPercent = req.AllocationPercent; a.StartDate = req.StartDate; a.EndDate = req.EndDate;
        string message = "Assignment updated.";
        if (a.AccessStatus == AccessStatus.Rejected)
        {
            a.AccessStatus = AccessStatus.PendingAccess;
            a.RejectionReason = null; a.ReviewedAt = null; a.ReviewedByUserId = null;
            a.RequestedAt = DateTime.UtcNow; a.RequestedByUserId = CurrentUserId;
            await _notify.ToRoleAsync(Roles.ITAdmin, $"Resubmitted access request: {a.Employee.FullName} → {p.Code} {p.Name}", "/it/access-requests");
            message = "Assignment resubmitted – waiting for IT access approval.";
        }
        await _db.SaveChangesAsync();
        return Ok(new { a.Id, a.AccessStatus, message });
    }

    /// <summary>Remove from project: current access ends, historical timesheet entries are kept.</summary>
    [HttpDelete("{id:int}/assignments/{assignmentId:int}")]
    [Authorize(Roles = Roles.ProjectManager)]
    public async Task<IActionResult> RemoveAssignment(int id, int assignmentId)
    {
        if (await OwnedProject(id) == null) return Error(404, "Project not found.");
        var a = await _db.ProjectAssignments.FirstOrDefaultAsync(x => x.Id == assignmentId && x.ProjectId == id);
        if (a == null || a.AccessStatus == AccessStatus.Removed) return Error(404, "Assignment not found.");
        a.AccessStatus = AccessStatus.Removed;
        a.RemovedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(new { message = "Employee removed from the project." });
    }

    /// <summary>Project-related time information for the PM (approved hours per member).</summary>
    [HttpGet("{id:int}/hours")]
    public async Task<IActionResult> Hours(int id)
    {
        if (!await Visible().AnyAsync(p => p.Id == id)) return Error(404, "Project not found.");
        var rows = await _db.TimesheetEntries.Where(en => en.ProjectId == id && en.IsConfirmed)
            .Join(_db.Timesheets.Where(t => t.Status == TimesheetStatus.Approved), en => en.TimesheetId, t => t.Id, (en, t) => new { t.EmployeeId, en.Hours })
            .GroupBy(x => x.EmployeeId)
            .Select(g => new { employeeId = g.Key, approvedHours = g.Sum(x => x.Hours) })
            .ToListAsync();
        var ids = rows.Select(r => r.employeeId).ToList();
        var names = await _db.Employees.Where(e => ids.Contains(e.Id)).ToDictionaryAsync(e => e.Id, e => e.FullName);
        return Ok(rows.Select(r => new { r.employeeId, employee = names.GetValueOrDefault(r.employeeId), r.approvedHours }));
    }

    // ----- helpers -----

    private static string? Validate(ProjectRequest r)
    {
        if (Blank(r.Code) || Blank(r.Name)) return "Project code and name are required.";
        if (r.StartDate == default) return "Start date is required.";
        if (r.EndDate != null && r.EndDate < r.StartDate) return "End date must be on or after the start date.";
        return null;
    }

    private static string? ValidateAssignment(Project p, AssignmentRequest r)
    {
        if (r.AllocationPercent < 1 || r.AllocationPercent > 100) return "Allocation must be between 1% and 100%.";
        if (r.StartDate == default || r.EndDate == default) return "Assignment start and end dates are required.";
        if (r.EndDate < r.StartDate) return "Assignment end date must be on or after the start date.";
        if (r.StartDate < p.StartDate || (p.EndDate != null && r.EndDate > p.EndDate))
            return "Assignment dates must be within the project dates.";
        return null;
    }

    /// <summary>Returns the total allocation % if it would go above 100% on overlapping dates, otherwise null.</summary>
    private async Task<int?> OverAllocation(int employeeId, int? ignoreAssignmentId, AssignmentRequest r)
    {
        var existing = await _db.ProjectAssignments
            .Where(a => a.EmployeeId == employeeId && a.Id != ignoreAssignmentId
                        && (a.AccessStatus == AccessStatus.Active || a.AccessStatus == AccessStatus.PendingAccess)
                        && a.StartDate <= r.EndDate && a.EndDate >= r.StartDate)
            .SumAsync(a => (int?)a.AllocationPercent) ?? 0;
        var total = existing + r.AllocationPercent;
        return total > 100 ? total : null;
    }
}
