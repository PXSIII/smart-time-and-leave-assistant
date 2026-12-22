using Microsoft.EntityFrameworkCore;
using SmartTime.Api.Models;
using SmartTime.Api.Services;

namespace SmartTime.Api.Data;

/// <summary>
/// Demo data for the Sprint 1 review: one account per role, organisation set-up, two projects,
/// one pending IT access request, one submitted timesheet, and DEMO Calendar/Jira/Git activity.
/// Runs only when the database is empty.
/// </summary>
public static class SeedData
{
    /// <summary>Creates the built-in internal work item if it is missing. Safe to run on every start.</summary>
    public static async Task EnsureInternalProjectAsync(AppDbContext db)
    {
        if (await db.Projects.AnyAsync(p => p.Code == InternalProject.Code)) return;
        var owner = await db.Users.Where(u => u.Roles.Any(r => r.Role == Roles.HRAdmin)).Select(u => (int?)u.Id).FirstOrDefaultAsync()
                    ?? await db.Users.Select(u => (int?)u.Id).FirstOrDefaultAsync();
        if (owner == null) return; // no users yet
        var p = new Project
        {
            Code = InternalProject.Code, Name = InternalProject.Name, IsBillable = false, Status = ProjectStatus.Active,
            Description = "Built-in item for time that is not spent on a client or internal project: meetings, training, administration and support.",
            StartDate = new DateOnly(2000, 1, 1), EndDate = null, CreatedByUserId = owner.Value
        };
        foreach (var t in InternalProject.Tasks) p.Tasks.Add(new ProjectTask { Name = t, PlannedHours = 1 });
        db.Projects.Add(p);
        await db.SaveChangesAsync();
    }

    public static async Task RunAsync(AppDbContext db, PasswordService pw, string demoPassword)
    {
        if (await db.Users.AnyAsync()) return;

        // ----- Organisation -----
        var eng = new Department { Name = "Engineering", Teams = { new Team { Name = "Platform" }, new Team { Name = "Product" } } };
        var hr = new Department { Name = "Human Resources", Teams = { new Team { Name = "People Operations" } } };
        var it = new Department { Name = "IT", Teams = { new Team { Name = "Infrastructure" } } };
        var fin = new Department { Name = "Finance", Teams = { new Team { Name = "Payroll" } } };
        var mgmt = new Department { Name = "Management" };
        db.Departments.AddRange(eng, hr, it, fin, mgmt);

        var swe = new JobRole { Title = "Software Engineer", Department = eng, ApprovedHeadcount = 6 };
        var qa = new JobRole { Title = "QA Engineer", Department = eng, ApprovedHeadcount = 3 };
        var em = new JobRole { Title = "Engineering Manager", Department = eng, ApprovedHeadcount = 2 };
        var pmRole = new JobRole { Title = "Project Manager", Department = eng, ApprovedHeadcount = 2 };
        var hrExec = new JobRole { Title = "HR Executive", Department = hr, ApprovedHeadcount = 2 };
        var itAdm = new JobRole { Title = "IT Administrator", Department = it, ApprovedHeadcount = 2 };
        var finExec = new JobRole { Title = "Finance Executive", Department = fin, ApprovedHeadcount = 2 };
        var director = new JobRole { Title = "Director of Operations", Department = mgmt, ApprovedHeadcount = 1 };
        db.JobRoles.AddRange(swe, qa, em, pmRole, hrExec, itAdm, finExec, director);

        var permanent = new EmploymentType { Name = "Permanent", StandardHoursPerWeek = 40, MaxHoursPerDay = 12, OvertimeAllowed = true, OvertimeMultiplier = 1.5m };
        var partTime = new EmploymentType { Name = "Part-Time", StandardHoursPerWeek = 24, MaxHoursPerDay = 10, OvertimeAllowed = false, OvertimeMultiplier = 1 };
        var contract = new EmploymentType { Name = "Contract", StandardHoursPerWeek = 40, MaxHoursPerDay = 12, OvertimeAllowed = true, OvertimeMultiplier = 1.5m };
        var intern = new EmploymentType { Name = "Intern", StandardHoursPerWeek = 40, MaxHoursPerDay = 9, OvertimeAllowed = false, OvertimeMultiplier = 1 };
        var vendor = new EmploymentType { Name = "Vendor", StandardHoursPerWeek = 40, MaxHoursPerDay = 12, OvertimeAllowed = true, OvertimeMultiplier = 1, HasLeaveBalance = false };
        db.EmploymentTypes.AddRange(permanent, partTime, contract, intern, vendor);

        var standard = new WorkSchedule { Name = "Standard (Mon–Fri)", WorkingDays = "Mon,Tue,Wed,Thu,Fri", StartTime = new TimeOnly(8, 30), EndTime = new TimeOnly(17, 30), BreakMinutes = 60 };
        var ptSchedule = new WorkSchedule { Name = "Part-Time (Mon–Wed)", WorkingDays = "Mon,Tue,Wed", StartTime = new TimeOnly(8, 30), EndTime = new TimeOnly(17, 30), BreakMinutes = 60 };
        WorkTimeService.ApplyCalculatedHours(standard);
        WorkTimeService.ApplyCalculatedHours(ptSchedule);
        db.WorkSchedules.AddRange(standard, ptSchedule);

        var year = DateTime.Today.Year;
        foreach (var y in new[] { year, year + 1 })
            foreach (var (date, name, type) in HolidayCalendar.For(y))
                db.Holidays.Add(new Holiday { Date = date, Name = name, Type = type });
        await db.SaveChangesAsync();

        // ----- People (one account per role) -----
        var today = DateOnly.FromDateTime(DateTime.Today);
        var joined = WorkTimeService.MondayOf(today).AddDays(-7 * 26);
        var hash = pw.Hash(demoPassword);

        Employee Person(string code, string name, string email, Department d, JobRole r, EmploymentType t, WorkSchedule s, params string[] roles)
        {
            var user = new User { Email = email, PasswordHash = hash };
            user.Roles.Add(new UserRole { Role = Roles.Employee });
            foreach (var role in roles) user.Roles.Add(new UserRole { Role = role });
            var e = new Employee
            {
                EmployeeCode = code, FullName = name, Email = email, Department = d, JobRole = r,
                EmploymentType = t, WorkSchedule = s, JoinDate = joined, User = user
            };
            db.Employees.Add(e);
            return e;
        }

        var chamari = Person("E007", "Chamari Wickramasinghe", "leader@smarttime.demo", mgmt, director, permanent, standard, Roles.Leadership, Roles.Manager);
        var dilani = Person("E002", "Dilani Fernando", "manager@smarttime.demo", eng, em, permanent, standard, Roles.Manager);
        var shanika = Person("E001", "Shanika Perera", "hr@smarttime.demo", hr, hrExec, permanent, standard, Roles.HRAdmin);
        var kasun = Person("E003", "Kasun Silva", "pm@smarttime.demo", eng, pmRole, permanent, standard, Roles.ProjectManager);
        var nimal = Person("E004", "Nimal Perera", "employee@smarttime.demo", eng, swe, permanent, standard);
        var ishara = Person("E005", "Ishara Jayawardena", "ishara@smarttime.demo", eng, qa, partTime, ptSchedule);
        var ruwan = Person("E006", "Ruwan Bandara", "it@smarttime.demo", it, itAdm, permanent, standard, Roles.ITAdmin);
        await db.SaveChangesAsync();

        dilani.Manager = chamari;
        foreach (var e in new[] { shanika, kasun, nimal, ishara, ruwan }) e.Manager = dilani;
        nimal.CalendarConnected = nimal.JiraConnected = nimal.GitConnected = true;
        await db.SaveChangesAsync();

        // ----- Projects, tasks and access -----
        var projStart = WorkTimeService.MondayOf(today).AddDays(-7 * 8);
        var payroll = new Project
        {
            Code = "PRJ-101", Name = "Payroll Revamp", Client = "Acme Retail (demo client)", IsBillable = true,
            Description = "Rebuild of the client's payroll module.", StartDate = projStart, EndDate = projStart.AddMonths(8),
            Status = ProjectStatus.Active, CreatedByUserId = kasun.UserId,
            Tasks = { new ProjectTask { Name = "API design", PlannedHours = 120 }, new ProjectTask { Name = "UI build", PlannedHours = 160 }, new ProjectTask { Name = "Testing", PlannedHours = 80 } }
        };
        var internalTools = new Project
        {
            Code = "PRJ-102", Name = "Internal Tools", Client = null, IsBillable = false,
            Description = "Internal developer tooling.", StartDate = projStart, EndDate = projStart.AddMonths(12),
            Status = ProjectStatus.Active, CreatedByUserId = kasun.UserId,
            Tasks = { new ProjectTask { Name = "Build scripts", PlannedHours = 40 } }
        };
        db.Projects.AddRange(payroll, internalTools);
        await db.SaveChangesAsync();

        ProjectAssignment Assign(Project p, Employee e, int pct, AccessStatus status) => new()
        {
            ProjectId = p.Id, EmployeeId = e.Id, AllocationPercent = pct, StartDate = p.StartDate, EndDate = p.EndDate!.Value,
            AccessStatus = status, RequestedByUserId = kasun.UserId, RequestedAt = DateTime.UtcNow.AddDays(-50),
            ReviewedByUserId = status == AccessStatus.Active ? ruwan.UserId : null,
            ReviewedAt = status == AccessStatus.Active ? DateTime.UtcNow.AddDays(-49) : null
        };
        db.ProjectAssignments.AddRange(
            Assign(payroll, nimal, 60, AccessStatus.Active),
            Assign(internalTools, nimal, 40, AccessStatus.Active),
            Assign(payroll, ishara, 80, AccessStatus.Active),
            Assign(payroll, kasun, 50, AccessStatus.Active),
            Assign(internalTools, dilani, 20, AccessStatus.Active));
        var pending = Assign(internalTools, ishara, 20, AccessStatus.PendingAccess);
        pending.RequestedAt = DateTime.UtcNow.AddHours(-3);
        db.ProjectAssignments.Add(pending);
        db.Notifications.Add(new Notification { UserId = ruwan.UserId, Message = "New project access request: Ishara Jayawardena → PRJ-102 Internal Tools", Link = "/it/access-requests" });
        await db.SaveChangesAsync();

        // ----- DEMO integration feed (Calendar / Jira / Git) for Nimal: last week and this week -----
        var thisMonday = WorkTimeService.MondayOf(today);
        foreach (var monday in new[] { thisMonday.AddDays(-7), thisMonday })
        {
            for (int d = 0; d < 5; d++)
            {
                var date = monday.AddDays(d);
                if (date > today) break;
                db.WorkActivities.AddRange(
                    new WorkActivity { EmployeeId = nimal.Id, Source = EntrySource.Calendar, Date = date, Hours = 1, ProjectId = payroll.Id, Description = d == 0 ? "Sprint planning meeting" : "Daily stand-up and client call" },
                    new WorkActivity { EmployeeId = nimal.Id, Source = EntrySource.Jira, Date = date, Hours = 5, ProjectId = payroll.Id, Description = $"PAY-{140 + d}: payroll calculation API" },
                    new WorkActivity { EmployeeId = nimal.Id, Source = EntrySource.Git, Date = date, Hours = 2, ProjectId = internalTools.Id, Description = $"Commits on build-scripts ({3 + d} commits)" });
            }
            // Activity without a project: not enough information, so no suggestion is made.
            db.WorkActivities.Add(new WorkActivity { EmployeeId = nimal.Id, Source = EntrySource.Calendar, Date = monday.AddDays(2), Hours = 1, ProjectId = null, Description = "Lunch & learn (no project)" });
        }
        await db.SaveChangesAsync();

        // ----- A submitted timesheet waiting for the manager (Ishara, last week) -----
        var lastMonday = thisMonday.AddDays(-7);
        var holidays = await db.Holidays.Where(h => h.Date >= lastMonday && h.Date <= lastMonday.AddDays(6)).Select(h => h.Date).ToListAsync();
        var ts = new Timesheet { EmployeeId = ishara.Id, WeekStart = lastMonday, SuggestionsGenerated = true };
        decimal total = 0;
        foreach (var dayCode in WorkTimeService.ParseDays(ptSchedule.WorkingDays))
        {
            var date = lastMonday.AddDays(Array.IndexOf(WorkTimeService.DayCodes, dayCode));
            if (holidays.Contains(date)) continue;
            ts.Entries.Add(new TimesheetEntry { ProjectId = payroll.Id, TaskId = payroll.Tasks[2].Id, Date = date, Hours = ptSchedule.HoursPerDay, Description = "Regression testing of payroll calculations", Source = EntrySource.Manual });
            total += ptSchedule.HoursPerDay;
        }
        if (total > 0)
        {
            ts.Status = TimesheetStatus.Submitted;
            ts.SubmittedAt = DateTime.UtcNow.AddHours(-20);
            ts.ManagerId = dilani.Id;
            ts.ExpectedHours = total;
            ts.TotalHours = total;
            db.Timesheets.Add(ts);
            db.Notifications.Add(new Notification { UserId = dilani.UserId, Message = $"Ishara Jayawardena submitted the timesheet for the week of {lastMonday:dd MMM yyyy} ({total} h).", Link = "/approvals" });
        }
        await db.SaveChangesAsync();
    }
}
