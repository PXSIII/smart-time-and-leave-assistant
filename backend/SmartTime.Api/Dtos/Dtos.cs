using SmartTime.Api.Models;

namespace SmartTime.Api.Dtos;

// ----- Auth -----
public record LoginRequest(string? Email, string? Password);
public record ForgotPasswordRequest(string? Email);
public record ResetPasswordRequest(string? Token, string? NewPassword, string? ConfirmPassword);

// ----- Organisation (PB-02) -----
public record DepartmentRequest(string? Name, bool IsActive = true);
public record TeamRequest(string? Name);
public record JobRoleRequest(string? Title, int DepartmentId, int ApprovedHeadcount, bool IsActive = true);
public record EmploymentTypeRequest(string? Name, decimal StandardHoursPerWeek, decimal MaxHoursPerDay, bool OvertimeAllowed,
    decimal OvertimeMultiplier, bool HasLeaveBalance, bool IsActive = true);
public record WorkScheduleRequest(string? Name, List<string>? WorkingDays, TimeOnly StartTime, TimeOnly EndTime, int BreakMinutes, bool IsActive = true);
public record HolidayRequest(DateOnly Date, string? Name, HolidayType Type = HolidayType.Organisational);
public record HolidayImportRequest(int Year);

// ----- Employees (PB-03) -----
public record CreateEmployeeRequest(
    string? EmployeeCode, string? FullName, string? Email, string? Phone,
    int DepartmentId, int? TeamId, int JobRoleId, int EmploymentTypeId, int WorkScheduleId,
    int? ManagerId, DateOnly JoinDate, List<string>? ExtraRoles);

public record UpdateEmployeeRequest(
    ChangeType ChangeType, DateOnly EffectiveDate,
    string? FullName, string? Phone,
    int? DepartmentId, int? TeamId, int? JobRoleId, int? EmploymentTypeId, int? WorkScheduleId,
    int? ManagerId, bool ClearManager, List<string>? ExtraRoles);

public record ExitEmployeeRequest(DateOnly ExitDate, string? Reason);

// ----- Projects (PB-04) -----
public record ProjectRequest(string? Code, string? Name, string? Description, string? Client, bool IsBillable,
    DateOnly StartDate, DateOnly? EndDate, ProjectStatus Status = ProjectStatus.Active);
public record TaskRequest(string? Name, decimal PlannedHours);
public record AssignmentRequest(int EmployeeId, int AllocationPercent, DateOnly StartDate, DateOnly EndDate, bool ConfirmOverAllocation);
public record RejectAccessRequest(string? Reason);

// ----- Timesheets (PB-05, PB-06) -----
public record EntryInput(int ProjectId, int? TaskId, DateOnly Date, decimal Hours, string? Description,
    EntrySource Source = EntrySource.Manual, bool IsConfirmed = true);
public record SaveEntriesRequest(List<EntryInput>? Entries);
public record ToolsRequest(bool CalendarConnected, bool JiraConnected, bool GitConnected);
public record DecisionRequest(string? Comment);
