namespace SmartTime.Api.Models;

// ---------- Accounts (PB-01) ----------

public class User
{
    public int Id { get; set; }
    public string Email { get; set; } = "";
    /// <summary>BCrypt hash. Null until the user activates the account and sets a password.</summary>
    public string? PasswordHash { get; set; }
    public bool IsActive { get; set; } = true;
    /// <summary>Incremented on logout / password change / deactivation so older tokens stop working.</summary>
    public int SessionVersion { get; set; }
    public DateTime? LastLoginAt { get; set; }
    /// <summary>SHA-256 hash of the reset / activation token (the raw token is only emailed).</summary>
    public string? ResetTokenHash { get; set; }
    public DateTime? ResetTokenExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<UserRole> Roles { get; set; } = new();
    public Employee? Employee { get; set; }
}

public class UserRole
{
    public int UserId { get; set; }
    public string Role { get; set; } = "";
    public User? User { get; set; }
}

public class LoginRecord
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public DateTime LoggedInAt { get; set; } = DateTime.UtcNow;
}

// ---------- Organisation set-up (PB-02) ----------

public class Department
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public List<Team> Teams { get; set; } = new();
}

public class Team
{
    public int Id { get; set; }
    public int DepartmentId { get; set; }
    public Department? Department { get; set; }
    public string Name { get; set; } = "";
}

public class JobRole
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public int DepartmentId { get; set; }
    public Department? Department { get; set; }
    public int ApprovedHeadcount { get; set; }
    public bool IsActive { get; set; } = true;
}

public class EmploymentType
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public decimal StandardHoursPerWeek { get; set; }
    public decimal MaxHoursPerDay { get; set; } = 12;
    public bool OvertimeAllowed { get; set; }
    public decimal OvertimeMultiplier { get; set; } = 1.5m;
    /// <summary>Vendors have no leave balance (used by leave features in Sprint 2).</summary>
    public bool HasLeaveBalance { get; set; } = true;
    public bool IsActive { get; set; } = true;
}

public class WorkSchedule
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    /// <summary>Comma-separated day codes, e.g. "Mon,Tue,Wed,Thu,Fri".</summary>
    public string WorkingDays { get; set; } = "Mon,Tue,Wed,Thu,Fri";
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public int BreakMinutes { get; set; }
    public decimal HoursPerDay { get; set; }
    public decimal ExpectedWeeklyHours { get; set; }
    public bool IsActive { get; set; } = true;
}

public class Holiday
{
    public int Id { get; set; }
    public DateOnly Date { get; set; }
    public string Name { get; set; } = "";
    public HolidayType Type { get; set; }
}

// ---------- Employees (PB-03) ----------

public class Employee
{
    public int Id { get; set; }
    public string EmployeeCode { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Phone { get; set; }

    public int DepartmentId { get; set; }
    public Department? Department { get; set; }
    public int? TeamId { get; set; }
    public Team? Team { get; set; }
    public int JobRoleId { get; set; }
    public JobRole? JobRole { get; set; }
    public int EmploymentTypeId { get; set; }
    public EmploymentType? EmploymentType { get; set; }
    public int WorkScheduleId { get; set; }
    public WorkSchedule? WorkSchedule { get; set; }

    /// <summary>Reporting (line) manager: decides who approves this employee's timesheets.</summary>
    public int? ManagerId { get; set; }
    public Employee? Manager { get; set; }

    public DateOnly JoinDate { get; set; }
    public DateOnly? ExitDate { get; set; }
    public EmployeeStatus Status { get; set; } = EmployeeStatus.Active;

    public int UserId { get; set; }
    public User? User { get; set; }

    // Work tools the employee has chosen to connect (privacy: only they see raw activity)
    public bool CalendarConnected { get; set; }
    public bool JiraConnected { get; set; }
    public bool GitConnected { get; set; }
}

public class EmployeeChange
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public ChangeType ChangeType { get; set; }
    public string Details { get; set; } = "";
    public DateOnly EffectiveDate { get; set; }
    public int ChangedByUserId { get; set; }
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
}

// ---------- Projects (PB-04) ----------

public class Project
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public string? Client { get; set; }
    public bool IsBillable { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public ProjectStatus Status { get; set; } = ProjectStatus.Active;
    public int CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<ProjectTask> Tasks { get; set; } = new();
    public List<ProjectAssignment> Assignments { get; set; } = new();
}

public class ProjectTask
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string Name { get; set; } = "";
    public decimal PlannedHours { get; set; }
}

public class ProjectAssignment
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public Project? Project { get; set; }
    public int EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public int AllocationPercent { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }

    public AccessStatus AccessStatus { get; set; } = AccessStatus.PendingAccess;
    public int RequestedByUserId { get; set; }
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
    public int? ReviewedByUserId { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? RejectionReason { get; set; }
    public DateTime? RemovedAt { get; set; }
}

// ---------- Timesheets (PB-05, PB-06) ----------

public class Timesheet
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    /// <summary>Monday of the week.</summary>
    public DateOnly WeekStart { get; set; }
    public TimesheetStatus Status { get; set; } = TimesheetStatus.Draft;
    /// <summary>Employee id of the manager the timesheet was submitted to.</summary>
    public int? ManagerId { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public decimal ExpectedHours { get; set; }
    public decimal TotalHours { get; set; }
    public bool SuggestionsGenerated { get; set; }

    public List<TimesheetEntry> Entries { get; set; } = new();
    public List<TimesheetApproval> Approvals { get; set; } = new();
}

public class TimesheetEntry
{
    public int Id { get; set; }
    public int TimesheetId { get; set; }
    public int ProjectId { get; set; }
    public Project? Project { get; set; }
    public int? TaskId { get; set; }
    public DateOnly Date { get; set; }
    public decimal Hours { get; set; }
    public string? Description { get; set; }
    public EntrySource Source { get; set; } = EntrySource.Manual;
    /// <summary>Suggested entries start unconfirmed and are never counted until the employee confirms them.</summary>
    public bool IsConfirmed { get; set; } = true;
}

public class TimesheetApproval
{
    public int Id { get; set; }
    public int TimesheetId { get; set; }
    /// <summary>Employee id of the deciding manager.</summary>
    public int ManagerId { get; set; }
    public Employee? Manager { get; set; }
    public Decision Decision { get; set; }
    public string? Comment { get; set; }
    public DateTime DecidedAt { get; set; } = DateTime.UtcNow;
}

// ---------- Cross-cutting ----------

public class Notification
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Message { get; set; } = "";
    public string? Link { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// DEMONSTRATION integration feed: activity that would come from Calendar / Jira / Git.
/// Seeded with demo data in Sprint 1 (no live external API calls).
/// </summary>
public class WorkActivity
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public EntrySource Source { get; set; }
    public DateOnly Date { get; set; }
    public decimal Hours { get; set; }
    public int? ProjectId { get; set; }
    public string Description { get; set; } = "";
}
