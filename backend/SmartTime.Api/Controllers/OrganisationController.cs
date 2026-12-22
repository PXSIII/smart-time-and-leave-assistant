using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartTime.Api.Data;
using SmartTime.Api.Dtos;
using SmartTime.Api.Models;
using SmartTime.Api.Services;

namespace SmartTime.Api.Controllers;

/// <summary>PB-02 Set up job roles and working hours (HR Admin).</summary>
[Route("api/org")]
[Authorize(Roles = Roles.HRAdmin)]
public class OrganisationController : ApiControllerBase
{
    private readonly AppDbContext _db;
    public OrganisationController(AppDbContext db) => _db = db;

    // ================= Departments and teams =================

    [HttpGet("departments")]
    public async Task<IActionResult> Departments() =>
        Ok(await _db.Departments.Include(d => d.Teams).OrderBy(d => d.Name)
            .Select(d => new { d.Id, d.Name, d.IsActive, teams = d.Teams.OrderBy(t => t.Name).Select(t => new { t.Id, t.Name }) })
            .ToListAsync());

    [HttpPost("departments")]
    public async Task<IActionResult> CreateDepartment(DepartmentRequest req)
    {
        if (Blank(req.Name)) return Error(400, "Department name is required.");
        var name = req.Name!.Trim();
        if (await _db.Departments.AnyAsync(d => d.Name.ToLower() == name.ToLower()))
            return Error(409, $"A department called \"{name}\" already exists.");
        var d = new Department { Name = name, IsActive = req.IsActive };
        _db.Departments.Add(d);
        await _db.SaveChangesAsync();
        return Ok(new { d.Id, d.Name, d.IsActive });
    }

    [HttpPut("departments/{id:int}")]
    public async Task<IActionResult> UpdateDepartment(int id, DepartmentRequest req)
    {
        var d = await _db.Departments.FindAsync(id);
        if (d == null) return Error(404, "Department not found.");
        if (Blank(req.Name)) return Error(400, "Department name is required.");
        var name = req.Name!.Trim();
        if (await _db.Departments.AnyAsync(x => x.Id != id && x.Name.ToLower() == name.ToLower()))
            return Error(409, $"A department called \"{name}\" already exists.");
        if (!req.IsActive && await _db.Employees.AnyAsync(e => e.DepartmentId == id && e.Status == EmployeeStatus.Active))
            return Error(409, "This department still has active employees. Move them before deactivating it.");
        d.Name = name;
        d.IsActive = req.IsActive;
        await _db.SaveChangesAsync();
        return Ok(new { d.Id, d.Name, d.IsActive });
    }

    [HttpPost("departments/{id:int}/teams")]
    public async Task<IActionResult> AddTeam(int id, TeamRequest req)
    {
        if (!await _db.Departments.AnyAsync(d => d.Id == id)) return Error(404, "Department not found.");
        if (Blank(req.Name)) return Error(400, "Team name is required.");
        var name = req.Name!.Trim();
        if (await _db.Teams.AnyAsync(t => t.DepartmentId == id && t.Name.ToLower() == name.ToLower()))
            return Error(409, $"This department already has a team called \"{name}\".");
        var t = new Team { DepartmentId = id, Name = name };
        _db.Teams.Add(t);
        await _db.SaveChangesAsync();
        return Ok(new { t.Id, t.Name });
    }

    [HttpPut("teams/{id:int}")]
    public async Task<IActionResult> UpdateTeam(int id, TeamRequest req)
    {
        var t = await _db.Teams.FindAsync(id);
        if (t == null) return Error(404, "Team not found.");
        if (Blank(req.Name)) return Error(400, "Team name is required.");
        var name = req.Name!.Trim();
        if (await _db.Teams.AnyAsync(x => x.Id != id && x.DepartmentId == t.DepartmentId && x.Name.ToLower() == name.ToLower()))
            return Error(409, $"This department already has a team called \"{name}\".");
        t.Name = name;
        await _db.SaveChangesAsync();
        return Ok(new { t.Id, t.Name });
    }

    // ================= Job roles and headcount =================

    [HttpGet("job-roles")]
    public async Task<IActionResult> JobRoles()
    {
        var counts = await _db.Employees.Where(e => e.Status == EmployeeStatus.Active)
            .GroupBy(e => e.JobRoleId).Select(g => new { g.Key, n = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.n);
        var roles = await _db.JobRoles.Include(j => j.Department).OrderBy(j => j.Department!.Name).ThenBy(j => j.Title).ToListAsync();
        return Ok(roles.Select(j =>
        {
            var filled = counts.GetValueOrDefault(j.Id);
            return new
            {
                j.Id, j.Title, j.DepartmentId, department = j.Department!.Name, j.ApprovedHeadcount, j.IsActive,
                filled, open = Math.Max(0, j.ApprovedHeadcount - filled),
                warning = j.ApprovedHeadcount < filled ? $"Approved headcount ({j.ApprovedHeadcount}) is below current staff ({filled})." : null
            };
        }));
    }

    [HttpPost("job-roles")]
    public Task<IActionResult> CreateJobRole(JobRoleRequest req) => SaveJobRole(null, req);

    [HttpPut("job-roles/{id:int}")]
    public Task<IActionResult> UpdateJobRole(int id, JobRoleRequest req) => SaveJobRole(id, req);

    private async Task<IActionResult> SaveJobRole(int? id, JobRoleRequest req)
    {
        if (Blank(req.Title)) return Error(400, "Job role title is required.");
        if (req.ApprovedHeadcount < 0) return Error(400, "Approved headcount cannot be negative.");
        var dept = await _db.Departments.FindAsync(req.DepartmentId);
        if (dept == null) return Error(400, "Select a valid department.");
        var title = req.Title!.Trim();
        if (await _db.JobRoles.AnyAsync(j => j.Id != id && j.DepartmentId == req.DepartmentId && j.Title.ToLower() == title.ToLower()))
            return Error(409, $"\"{title}\" already exists in {dept.Name}.");

        JobRole role;
        if (id == null)
        {
            role = new JobRole();
            _db.JobRoles.Add(role);
        }
        else
        {
            role = await _db.JobRoles.FindAsync(id.Value) ?? throw new KeyNotFoundException();
        }
        role.Title = title;
        role.DepartmentId = req.DepartmentId;
        role.ApprovedHeadcount = req.ApprovedHeadcount;
        role.IsActive = req.IsActive;
        await _db.SaveChangesAsync();

        var filled = await _db.Employees.CountAsync(e => e.JobRoleId == role.Id && e.Status == EmployeeStatus.Active);
        string? warning = req.ApprovedHeadcount < filled
            ? $"Headcount warning: approved headcount ({req.ApprovedHeadcount}) is below current staff ({filled})."
            : null;
        return Ok(new { role.Id, role.Title, role.DepartmentId, role.ApprovedHeadcount, filled, warning });
    }

    // ================= Employment types =================

    [HttpGet("employment-types")]
    public async Task<IActionResult> EmploymentTypes() =>
        Ok(await _db.EmploymentTypes.OrderBy(e => e.Name).ToListAsync());

    [HttpPost("employment-types")]
    public Task<IActionResult> CreateEmploymentType(EmploymentTypeRequest req) => SaveEmploymentType(null, req);

    [HttpPut("employment-types/{id:int}")]
    public Task<IActionResult> UpdateEmploymentType(int id, EmploymentTypeRequest req) => SaveEmploymentType(id, req);

    private async Task<IActionResult> SaveEmploymentType(int? id, EmploymentTypeRequest req)
    {
        if (Blank(req.Name)) return Error(400, "Employment type name is required.");
        if (req.StandardHoursPerWeek <= 0 || req.StandardHoursPerWeek > 84) return Error(400, "Standard hours per week must be between 0 and 84.");
        if (req.MaxHoursPerDay <= 0 || req.MaxHoursPerDay > 24) return Error(400, "Maximum hours per day must be between 0 and 24.");
        if (req.OvertimeAllowed && req.OvertimeMultiplier < 1) return Error(400, "Overtime multiplier must be at least 1.");
        var name = req.Name!.Trim();
        if (await _db.EmploymentTypes.AnyAsync(e => e.Id != id && e.Name.ToLower() == name.ToLower()))
            return Error(409, $"Employment type \"{name}\" already exists.");

        EmploymentType t;
        if (id == null) { t = new EmploymentType(); _db.EmploymentTypes.Add(t); }
        else t = await _db.EmploymentTypes.FindAsync(id.Value) ?? throw new KeyNotFoundException();
        t.Name = name;
        t.StandardHoursPerWeek = req.StandardHoursPerWeek;
        t.MaxHoursPerDay = req.MaxHoursPerDay;
        t.OvertimeAllowed = req.OvertimeAllowed;
        t.OvertimeMultiplier = req.OvertimeAllowed ? req.OvertimeMultiplier : 1;
        t.HasLeaveBalance = req.HasLeaveBalance;
        t.IsActive = req.IsActive;
        await _db.SaveChangesAsync();
        return Ok(t);
    }

    // ================= Work schedules =================

    [HttpGet("work-schedules")]
    public async Task<IActionResult> WorkSchedules() =>
        Ok(await _db.WorkSchedules.OrderBy(w => w.Name).ToListAsync());

    [HttpPost("work-schedules")]
    public Task<IActionResult> CreateSchedule(WorkScheduleRequest req) => SaveSchedule(null, req);

    [HttpPut("work-schedules/{id:int}")]
    public Task<IActionResult> UpdateSchedule(int id, WorkScheduleRequest req) => SaveSchedule(id, req);

    private async Task<IActionResult> SaveSchedule(int? id, WorkScheduleRequest req)
    {
        if (Blank(req.Name)) return Error(400, "Schedule name is required.");
        var days = WorkTimeService.ParseDays(string.Join(',', req.WorkingDays ?? new List<string>()));
        if (days.Count == 0) return Error(400, "Select at least one working day.");
        if (req.EndTime <= req.StartTime) return Error(400, "End time must be after start time.");
        if (req.BreakMinutes < 0) return Error(400, "Break cannot be negative.");
        var perDay = WorkTimeService.CalculateHoursPerDay(req.StartTime, req.EndTime, req.BreakMinutes);
        if (perDay == null) return Error(400, "The break is longer than the working day.");
        var name = req.Name!.Trim();
        if (await _db.WorkSchedules.AnyAsync(w => w.Id != id && w.Name.ToLower() == name.ToLower()))
            return Error(409, $"Schedule \"{name}\" already exists.");

        WorkSchedule s;
        if (id == null) { s = new WorkSchedule(); _db.WorkSchedules.Add(s); }
        else s = await _db.WorkSchedules.FindAsync(id.Value) ?? throw new KeyNotFoundException();
        s.Name = name;
        s.WorkingDays = string.Join(',', WorkTimeService.DayCodes.Where(days.Contains));
        s.StartTime = req.StartTime;
        s.EndTime = req.EndTime;
        s.BreakMinutes = req.BreakMinutes;
        s.IsActive = req.IsActive;
        WorkTimeService.ApplyCalculatedHours(s);
        await _db.SaveChangesAsync();
        return Ok(s);
    }

    // ================= Holiday calendar =================

    [HttpGet("holidays")]
    public async Task<IActionResult> Holidays([FromQuery] int? year)
    {
        var y = year ?? DateTime.Today.Year;
        var from = new DateOnly(y, 1, 1);
        var to = new DateOnly(y, 12, 31);
        return Ok(await _db.Holidays.Where(h => h.Date >= from && h.Date <= to).OrderBy(h => h.Date).ToListAsync());
    }

    [HttpPost("holidays")]
    public async Task<IActionResult> AddHoliday(HolidayRequest req)
    {
        if (Blank(req.Name)) return Error(400, "Holiday name is required.");
        if (await _db.Holidays.AnyAsync(h => h.Date == req.Date))
            return Error(409, $"{req.Date:yyyy-MM-dd} is already a holiday.");
        var h = new Holiday { Date = req.Date, Name = req.Name!.Trim(), Type = req.Type };
        _db.Holidays.Add(h);
        await _db.SaveChangesAsync();
        return Ok(h);
    }

    [HttpPut("holidays/{id:int}")]
    public async Task<IActionResult> UpdateHoliday(int id, HolidayRequest req)
    {
        var h = await _db.Holidays.FindAsync(id);
        if (h == null) return Error(404, "Holiday not found.");
        if (Blank(req.Name)) return Error(400, "Holiday name is required.");
        if (await _db.Holidays.AnyAsync(x => x.Id != id && x.Date == req.Date))
            return Error(409, $"{req.Date:yyyy-MM-dd} is already a holiday.");
        h.Date = req.Date; h.Name = req.Name!.Trim(); h.Type = req.Type;
        await _db.SaveChangesAsync();
        return Ok(h);
    }

    [HttpDelete("holidays/{id:int}")]
    public async Task<IActionResult> DeleteHoliday(int id)
    {
        var h = await _db.Holidays.FindAsync(id);
        if (h == null) return Error(404, "Holiday not found.");
        _db.Holidays.Remove(h);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Imports public and Poya holidays for a year, skipping dates that already exist (no duplicates).</summary>
    [HttpPost("holidays/import")]
    public async Task<IActionResult> ImportHolidays(HolidayImportRequest req)
    {
        if (req.Year < 2000 || req.Year > 2100) return Error(400, "Enter a valid year.");
        var existing = (await _db.Holidays.Select(h => h.Date).ToListAsync()).ToHashSet();
        var added = new List<Holiday>();
        foreach (var (date, name, type) in HolidayCalendar.For(req.Year))
        {
            if (existing.Contains(date)) continue;
            var h = new Holiday { Date = date, Name = name, Type = type };
            _db.Holidays.Add(h);
            added.Add(h);
        }
        await _db.SaveChangesAsync();
        return Ok(new
        {
            added = added.Count,
            skipped = HolidayCalendar.For(req.Year).Count - added.Count,
            note = "Poya dates are calculated and moving holidays are not included. Please check the list against the official gazette.",
            holidays = added
        });
    }
}
