using System.Net.Mail;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartTime.Api.Data;
using SmartTime.Api.Dtos;
using SmartTime.Api.Models;
using SmartTime.Api.Services;

namespace SmartTime.Api.Controllers;

/// <summary>PB-03 Manage employee records (HR Admin).</summary>
[Route("api/employees")]
[Authorize(Roles = Roles.HRAdmin)]
public class EmployeesController : ApiControllerBase
{
    private readonly AppDbContext _db;
    private readonly PasswordService _pw;
    private readonly EmailService _email;
    private readonly IConfiguration _cfg;

    public EmployeesController(AppDbContext db, PasswordService pw, EmailService email, IConfiguration cfg)
    {
        _db = db; _pw = pw; _email = email; _cfg = cfg;
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? q, [FromQuery] int? departmentId, [FromQuery] bool includeExited = false)
    {
        var query = _db.Employees.Include(e => e.Department).Include(e => e.JobRole).Include(e => e.EmploymentType)
            .Include(e => e.Manager).AsQueryable();
        if (!includeExited) query = query.Where(e => e.Status == EmployeeStatus.Active);
        if (departmentId != null) query = query.Where(e => e.DepartmentId == departmentId);
        if (!Blank(q))
        {
            var term = $"%{q!.Trim()}%";
            query = query.Where(e => EF.Functions.ILike(e.FullName, term) || EF.Functions.ILike(e.Email, term)
                                  || EF.Functions.ILike(e.EmployeeCode, term) || EF.Functions.ILike(e.Department!.Name, term));
        }
        var list = await query.OrderBy(e => e.FullName).Select(e => new
        {
            e.Id, e.EmployeeCode, e.FullName, e.Email,
            department = e.Department!.Name, jobRole = e.JobRole!.Title, employmentType = e.EmploymentType!.Name,
            manager = e.Manager == null ? null : e.Manager.FullName, e.Status
        }).ToListAsync();
        return Ok(list);
    }

    /// <summary>Employees who hold the Manager role (for the reporting-manager dropdown).</summary>
    [HttpGet("managers")]
    public async Task<IActionResult> Managers() =>
        Ok(await _db.Employees.Where(e => e.Status == EmployeeStatus.Active && e.User!.Roles.Any(r => r.Role == Roles.Manager))
            .OrderBy(e => e.FullName).Select(e => new { e.Id, e.FullName, e.EmployeeCode }).ToListAsync());

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var e = await _db.Employees.Include(x => x.Department).Include(x => x.Team).Include(x => x.JobRole)
            .Include(x => x.EmploymentType).Include(x => x.WorkSchedule).Include(x => x.Manager)
            .Include(x => x.User).ThenInclude(u => u!.Roles)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (e == null) return Error(404, "Employee not found.");
        var history = await _db.EmployeeChanges.Where(c => c.EmployeeId == id).OrderByDescending(c => c.ChangedAt).ToListAsync();
        return Ok(new
        {
            e.Id, e.EmployeeCode, e.FullName, e.Email, e.Phone,
            e.DepartmentId, department = e.Department!.Name, e.TeamId, team = e.Team?.Name,
            e.JobRoleId, jobRole = e.JobRole!.Title,
            e.EmploymentTypeId, employmentType = e.EmploymentType!.Name,
            e.WorkScheduleId, workSchedule = e.WorkSchedule!.Name, expectedWeeklyHours = e.WorkSchedule.ExpectedWeeklyHours,
            e.ManagerId, manager = e.Manager?.FullName,
            e.JoinDate, e.ExitDate, e.Status,
            accountActive = e.User!.IsActive,
            accountActivated = e.User.PasswordHash != null,
            roles = e.User.Roles.Select(r => r.Role),
            history
        });
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateEmployeeRequest req)
    {
        // ----- validation -----
        if (Blank(req.EmployeeCode) || Blank(req.FullName) || Blank(req.Email))
            return Error(400, "Employee ID, full name and email are required.");
        if (!IsValidEmail(req.Email!)) return Error(400, "Enter a valid email address.");
        if (req.JoinDate == default) return Error(400, "Start date is required.");

        var code = req.EmployeeCode!.Trim();
        var email = req.Email!.Trim().ToLowerInvariant();
        if (await _db.Employees.AnyAsync(e => e.EmployeeCode == code)) return Error(409, $"Employee ID {code} is already in use.");
        if (await _db.Users.AnyAsync(u => u.Email == email)) return Error(409, $"An account with {email} already exists.");

        var refError = await CheckReferences(req.DepartmentId, req.TeamId, req.JobRoleId, req.EmploymentTypeId, req.WorkScheduleId, req.ManagerId, null);
        if (refError != null) return Error(400, refError);

        var extraRoles = CleanRoles(req.ExtraRoles);
        if (extraRoles == null) return Error(400, "One of the selected system roles is not valid.");

        // ----- headcount check (include: Check Headcount Availability) -----
        var role = await _db.JobRoles.FindAsync(req.JobRoleId);
        var filled = await _db.Employees.CountAsync(e => e.JobRoleId == req.JobRoleId && e.Status == EmployeeStatus.Active);
        if (filled >= role!.ApprovedHeadcount)
            return Error(409, $"No open position: {role.Title} has {filled} of {role.ApprovedHeadcount} approved positions filled.");

        // ----- save record + user account in one transaction -----
        await using var tx = await _db.Database.BeginTransactionAsync();
        var user = new User { Email = email, IsActive = true };
        user.Roles.Add(new UserRole { Role = Roles.Employee });
        foreach (var r in extraRoles) user.Roles.Add(new UserRole { Role = r });
        var (raw, hash) = _pw.NewOneTimeToken();
        user.ResetTokenHash = hash;
        user.ResetTokenExpiresAt = DateTime.UtcNow.AddHours(72);
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        var emp = new Employee
        {
            EmployeeCode = code, FullName = req.FullName!.Trim(), Email = email, Phone = req.Phone?.Trim(),
            DepartmentId = req.DepartmentId, TeamId = req.TeamId, JobRoleId = req.JobRoleId,
            EmploymentTypeId = req.EmploymentTypeId, WorkScheduleId = req.WorkScheduleId,
            ManagerId = req.ManagerId, JoinDate = req.JoinDate, UserId = user.Id
        };
        _db.Employees.Add(emp);
        await _db.SaveChangesAsync();
        _db.EmployeeChanges.Add(new EmployeeChange
        {
            EmployeeId = emp.Id, ChangeType = ChangeType.DetailsUpdate, Details = "Employee record created",
            EffectiveDate = req.JoinDate, ChangedByUserId = CurrentUserId
        });
        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        // ----- login details email (activation link: the employee sets their own password) -----
        var link = $"{_cfg["FrontendUrl"]}/reset-password?token={raw}&activate=1";
        _email.Send(email, "Your Smart Time account",
            $"Hello {emp.FullName},\n\nAn account has been created for you.\nUsername: {email}\n\n" +
            $"Set your password using this link (valid for 72 hours):\n{link}\n");

        var schedule = await _db.WorkSchedules.FindAsync(req.WorkScheduleId);
        return Ok(new { emp.Id, emp.EmployeeCode, emp.FullName, expectedWeeklyHours = schedule!.ExpectedWeeklyHours,
            message = "Employee saved. Login details have been emailed." });
    }

    /// <summary>Promotion, transfer, employment-type or schedule change, manager change, or details update — with an effective date.</summary>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UpdateEmployeeRequest req)
    {
        var e = await _db.Employees.Include(x => x.User).ThenInclude(u => u!.Roles).FirstOrDefaultAsync(x => x.Id == id);
        if (e == null) return Error(404, "Employee not found.");
        if (e.Status == EmployeeStatus.Exited) return Error(409, "This employee has exited and can no longer be changed.");
        if (req.EffectiveDate == default) return Error(400, "Effective date is required.");
        if (req.EffectiveDate < e.JoinDate) return Error(400, "Effective date cannot be before the start date.");

        int dept = req.DepartmentId ?? e.DepartmentId;
        int? team = req.DepartmentId != null && req.DepartmentId != e.DepartmentId ? req.TeamId : (req.TeamId ?? e.TeamId);
        int jobRole = req.JobRoleId ?? e.JobRoleId;
        int type = req.EmploymentTypeId ?? e.EmploymentTypeId;
        int schedule = req.WorkScheduleId ?? e.WorkScheduleId;
        int? manager = req.ClearManager ? null : (req.ManagerId ?? e.ManagerId);

        var refError = await CheckReferences(dept, team, jobRole, type, schedule, manager, e.Id);
        if (refError != null) return Error(400, refError);

        if (jobRole != e.JobRoleId)
        {
            var role = await _db.JobRoles.FindAsync(jobRole);
            var filled = await _db.Employees.CountAsync(x => x.JobRoleId == jobRole && x.Status == EmployeeStatus.Active);
            if (filled >= role!.ApprovedHeadcount)
                return Error(409, $"No open position: {role.Title} has {filled} of {role.ApprovedHeadcount} approved positions filled.");
        }

        var changes = new List<string>();
        if (!Blank(req.FullName) && req.FullName!.Trim() != e.FullName) { changes.Add($"Name: {e.FullName} → {req.FullName.Trim()}"); e.FullName = req.FullName.Trim(); }
        if (req.Phone != null && req.Phone.Trim() != (e.Phone ?? "")) { changes.Add("Phone updated"); e.Phone = req.Phone.Trim(); }
        if (dept != e.DepartmentId) changes.Add($"Department changed (id {e.DepartmentId} → {dept})");
        if (team != e.TeamId) changes.Add("Team changed");
        if (jobRole != e.JobRoleId) changes.Add($"Job role changed (id {e.JobRoleId} → {jobRole})");
        if (type != e.EmploymentTypeId) changes.Add($"Employment type changed (id {e.EmploymentTypeId} → {type})");
        if (schedule != e.WorkScheduleId) changes.Add($"Work schedule changed (id {e.WorkScheduleId} → {schedule}); expected hours recalculated");
        if (manager != e.ManagerId) changes.Add("Reporting manager changed; future timesheets go to the new manager");
        e.DepartmentId = dept; e.TeamId = team; e.JobRoleId = jobRole; e.EmploymentTypeId = type;
        e.WorkScheduleId = schedule; e.ManagerId = manager;

        if (req.ExtraRoles != null)
        {
            var extra = CleanRoles(req.ExtraRoles);
            if (extra == null) return Error(400, "One of the selected system roles is not valid.");
            var wanted = extra.Append(Roles.Employee).ToHashSet();
            var current = e.User!.Roles.Select(r => r.Role).ToHashSet();
            if (!wanted.SetEquals(current))
            {
                e.User.Roles.RemoveAll(r => !wanted.Contains(r.Role));
                foreach (var r in wanted.Where(r => !current.Contains(r))) e.User.Roles.Add(new UserRole { Role = r });
                e.User.SessionVersion++; // permissions changed: user must log in again
                changes.Add($"System roles: {string.Join(", ", wanted)}");
            }
        }

        if (changes.Count == 0) return Error(400, "No changes to save.");
        _db.EmployeeChanges.Add(new EmployeeChange
        {
            EmployeeId = e.Id, ChangeType = req.ChangeType, Details = string.Join("; ", changes),
            EffectiveDate = req.EffectiveDate, ChangedByUserId = CurrentUserId
        });
        await _db.SaveChangesAsync();
        return Ok(new { message = "Changes saved.", changes });
    }

    /// <summary>Record exit: saves the exit date, deactivates the account and removes project access. History is kept.</summary>
    [HttpPost("{id:int}/exit")]
    public async Task<IActionResult> Exit(int id, ExitEmployeeRequest req)
    {
        var e = await _db.Employees.Include(x => x.User).FirstOrDefaultAsync(x => x.Id == id);
        if (e == null) return Error(404, "Employee not found.");
        if (e.Status == EmployeeStatus.Exited) return Error(409, "This employee has already exited.");
        if (req.ExitDate == default) return Error(400, "Exit date is required.");
        if (req.ExitDate < e.JoinDate) return Error(400, "Exit date cannot be before the start date.");
        if (await _db.Employees.AnyAsync(x => x.ManagerId == id && x.Status == EmployeeStatus.Active))
            return Error(409, "This employee still manages other employees. Assign them a new manager first.");

        await using var tx = await _db.Database.BeginTransactionAsync();
        e.Status = EmployeeStatus.Exited;
        e.ExitDate = req.ExitDate;
        e.User!.IsActive = false;
        e.User.SessionVersion++;
        var assignments = await _db.ProjectAssignments
            .Where(a => a.EmployeeId == id && (a.AccessStatus == AccessStatus.Active || a.AccessStatus == AccessStatus.PendingAccess))
            .ToListAsync();
        foreach (var a in assignments) { a.AccessStatus = AccessStatus.Removed; a.RemovedAt = DateTime.UtcNow; }
        _db.EmployeeChanges.Add(new EmployeeChange
        {
            EmployeeId = id, ChangeType = ChangeType.Exit, EffectiveDate = req.ExitDate, ChangedByUserId = CurrentUserId,
            Details = $"Exit recorded{(Blank(req.Reason) ? "" : ": " + req.Reason!.Trim())}. Account deactivated; {assignments.Count} project assignment(s) removed."
        });
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return Ok(new { message = "Exit recorded and user account deactivated." });
    }

    // ----- helpers -----

    private async Task<string?> CheckReferences(int dept, int? team, int jobRole, int type, int schedule, int? manager, int? selfId)
    {
        var d = await _db.Departments.FindAsync(dept);
        if (d == null || !d.IsActive) return "Select an active department.";
        if (team != null && !await _db.Teams.AnyAsync(t => t.Id == team && t.DepartmentId == dept)) return "The team must belong to the selected department.";
        var r = await _db.JobRoles.FindAsync(jobRole);
        if (r == null || !r.IsActive || r.DepartmentId != dept) return "Select an active job role from the selected department.";
        if (!await _db.EmploymentTypes.AnyAsync(t => t.Id == type && t.IsActive)) return "Select an active employment type.";
        if (!await _db.WorkSchedules.AnyAsync(s => s.Id == schedule && s.IsActive)) return "Select an active work schedule.";
        if (manager != null)
        {
            if (manager == selfId) return "An employee cannot be their own manager.";
            var ok = await _db.Employees.AnyAsync(e => e.Id == manager && e.Status == EmployeeStatus.Active
                                                      && e.User!.Roles.Any(x => x.Role == Roles.Manager));
            if (!ok) return "The reporting manager must be an active employee with the Manager role.";
        }
        return null;
    }

    private static List<string>? CleanRoles(List<string>? roles)
    {
        var list = (roles ?? new List<string>()).Select(r => r.Trim()).Where(r => r != Roles.Employee).Distinct().ToList();
        return list.All(r => Roles.All.Contains(r)) ? list : null;
    }

    private static bool IsValidEmail(string email)
    {
        try { var m = new MailAddress(email.Trim()); return m.Address == email.Trim() && email.Contains('.'); }
        catch { return false; }
    }
}
