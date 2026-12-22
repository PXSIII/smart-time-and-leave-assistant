namespace SmartTime.Api.Models;

/// <summary>System roles. A user can hold several (e.g. a Manager is also an Employee).</summary>
/// <summary>
/// Built-in "Internal / non-project work" item. Every employee can log time against it without an
/// assignment or IT access, so everyone has a timesheet (meetings, training, admin, HR/IT work, management).
/// </summary>
public static class InternalProject
{
    public const string Code = "INTERNAL";
    public const string Name = "Internal / non-project work";
    public static readonly string[] Tasks = { "Meetings", "Training", "Administration", "Support" };
}

public static class Roles
{
    public const string Employee = "Employee";
    public const string Manager = "Manager";
    public const string ProjectManager = "ProjectManager";
    public const string HRAdmin = "HRAdmin";
    public const string ITAdmin = "ITAdmin";
    public const string Leadership = "Leadership";

    public static readonly string[] All = { Employee, Manager, ProjectManager, HRAdmin, ITAdmin, Leadership };
}

public enum EmployeeStatus { Active, Exited }

public enum ProjectStatus { Planned, Active, OnHold, Completed }

/// <summary>Project access is granted by IT Admin after the PM assigns an employee.</summary>
public enum AccessStatus { PendingAccess, Active, Rejected, Removed }

public enum TimesheetStatus { Draft, Submitted, Approved, Rejected }

public enum EntrySource { Manual, Planned, Calendar, Jira, Git }

public enum HolidayType { Public, Poya, Organisational }

public enum ChangeType { DetailsUpdate, Promotion, Transfer, EmploymentTypeChange, ScheduleChange, ManagerChange, Exit }

public enum Decision { Approved, Rejected }
