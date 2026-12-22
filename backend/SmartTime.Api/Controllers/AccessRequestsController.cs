using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartTime.Api.Data;
using SmartTime.Api.Dtos;
using SmartTime.Api.Models;
using SmartTime.Api.Services;

namespace SmartTime.Api.Controllers;

/// <summary>PB-04 Project access: IT Admin grants or rejects access requested by Project Managers.</summary>
[Route("api/access-requests")]
[Authorize(Roles = Roles.ITAdmin)]
public class AccessRequestsController : ApiControllerBase
{
    private readonly AppDbContext _db;
    private readonly NotificationService _notify;

    public AccessRequestsController(AppDbContext db, NotificationService notify) { _db = db; _notify = notify; }

    /// <summary>status=pending (default) or status=history.</summary>
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string status = "pending")
    {
        var q = _db.ProjectAssignments.AsQueryable();
        q = status == "history"
            ? q.Where(a => a.AccessStatus == AccessStatus.Active || a.AccessStatus == AccessStatus.Rejected || a.ReviewedAt != null)
            : q.Where(a => a.AccessStatus == AccessStatus.PendingAccess);

        var rows = await q.OrderByDescending(a => status == "history" ? a.ReviewedAt : a.RequestedAt)
            .Select(a => new
            {
                a.Id,
                employee = a.Employee!.FullName, employeeCode = a.Employee.EmployeeCode, employeeStatus = a.Employee.Status,
                project = a.Project!.Name, projectCode = a.Project.Code,
                a.AllocationPercent, a.StartDate, a.EndDate, a.AccessStatus, a.RequestedAt, a.ReviewedAt, a.RejectionReason,
                requestedBy = _db.Employees.Where(e => e.UserId == a.RequestedByUserId).Select(e => e.FullName).FirstOrDefault(),
                reviewedBy = _db.Employees.Where(e => e.UserId == a.ReviewedByUserId).Select(e => e.FullName).FirstOrDefault()
            }).ToListAsync();
        return Ok(rows);
    }

    [HttpPost("{id:int}/grant")]
    public async Task<IActionResult> Grant(int id)
    {
        var a = await _db.ProjectAssignments.Include(x => x.Employee).Include(x => x.Project).FirstOrDefaultAsync(x => x.Id == id);
        if (a == null) return Error(404, "Access request not found.");
        if (a.AccessStatus != AccessStatus.PendingAccess) return Error(409, "This request has already been decided.");
        if (a.Employee!.Status != EmployeeStatus.Active) return Error(400, "Access cannot be granted to an employee who has exited.");

        a.AccessStatus = AccessStatus.Active;
        a.ReviewedByUserId = CurrentUserId;
        a.ReviewedAt = DateTime.UtcNow;
        _notify.ToUser(a.Employee.UserId, $"You now have access to {a.Project!.Code} {a.Project.Name}. It appears in your timesheet.", "/timesheet");
        _notify.ToUser(a.RequestedByUserId, $"IT granted access for {a.Employee.FullName} on {a.Project.Code}.", $"/projects/{a.ProjectId}");
        await _db.SaveChangesAsync();
        return Ok(new { message = "Access granted. The project now appears in the employee's timesheet." });
    }

    [HttpPost("{id:int}/reject")]
    public async Task<IActionResult> Reject(int id, RejectAccessRequest req)
    {
        if (Blank(req.Reason)) return Error(400, "A reason is required to reject access.");
        var a = await _db.ProjectAssignments.Include(x => x.Employee).Include(x => x.Project).FirstOrDefaultAsync(x => x.Id == id);
        if (a == null) return Error(404, "Access request not found.");
        if (a.AccessStatus != AccessStatus.PendingAccess) return Error(409, "This request has already been decided.");

        a.AccessStatus = AccessStatus.Rejected;
        a.RejectionReason = req.Reason!.Trim();
        a.ReviewedByUserId = CurrentUserId;
        a.ReviewedAt = DateTime.UtcNow;
        _notify.ToUser(a.RequestedByUserId,
            $"IT rejected access for {a.Employee!.FullName} on {a.Project!.Code}: {a.RejectionReason}", $"/projects/{a.ProjectId}");
        await _db.SaveChangesAsync();
        return Ok(new { message = "Access rejected. The project manager has been notified." });
    }
}
