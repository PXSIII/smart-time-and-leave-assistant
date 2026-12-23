using Microsoft.EntityFrameworkCore;
using SmartTime.Api.Models;
using Microsoft.EntityFrameworkCore.Design;

namespace SmartTime.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<LoginRecord> LoginRecords => Set<LoginRecord>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<JobRole> JobRoles => Set<JobRole>();
    public DbSet<EmploymentType> EmploymentTypes => Set<EmploymentType>();
    public DbSet<WorkSchedule> WorkSchedules => Set<WorkSchedule>();
    public DbSet<Holiday> Holidays => Set<Holiday>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<EmployeeChange> EmployeeChanges => Set<EmployeeChange>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectTask> ProjectTasks => Set<ProjectTask>();
    public DbSet<ProjectAssignment> ProjectAssignments => Set<ProjectAssignment>();
    public DbSet<Timesheet> Timesheets => Set<Timesheet>();
    public DbSet<TimesheetEntry> TimesheetEntries => Set<TimesheetEntry>();
    public DbSet<TimesheetApproval> TimesheetApprovals => Set<TimesheetApproval>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<WorkActivity> WorkActivities => Set<WorkActivity>();

    protected override void ConfigureConventions(ModelConfigurationBuilder b)
    {
        b.Properties<decimal>().HavePrecision(8, 2);
        // Store enums as readable text
        b.Properties<EmployeeStatus>().HaveConversion<string>();
        b.Properties<ProjectStatus>().HaveConversion<string>();
        b.Properties<AccessStatus>().HaveConversion<string>();
        b.Properties<TimesheetStatus>().HaveConversion<string>();
        b.Properties<EntrySource>().HaveConversion<string>();
        b.Properties<HolidayType>().HaveConversion<string>();
        b.Properties<ChangeType>().HaveConversion<string>();
        b.Properties<Decision>().HaveConversion<string>();
    }

    protected override void OnModelCreating(ModelBuilder m)
    {
        m.Entity<User>().HasIndex(u => u.Email).IsUnique();
        m.Entity<User>().Property(u => u.Email).HasMaxLength(200).IsRequired();

        m.Entity<UserRole>().HasKey(r => new { r.UserId, r.Role });
        m.Entity<UserRole>().Property(r => r.Role).HasMaxLength(30);
        m.Entity<UserRole>().HasOne(r => r.User).WithMany(u => u.Roles).HasForeignKey(r => r.UserId);

        m.Entity<Department>().HasIndex(d => d.Name).IsUnique();
        m.Entity<Department>().Property(d => d.Name).HasMaxLength(100).IsRequired();
        m.Entity<Team>().HasIndex(t => new { t.DepartmentId, t.Name }).IsUnique();
        m.Entity<JobRole>().HasIndex(j => new { j.DepartmentId, j.Title }).IsUnique();
        m.Entity<JobRole>().ToTable(t => t.HasCheckConstraint("CK_JobRole_Headcount", "\"ApprovedHeadcount\" >= 0"));
        m.Entity<EmploymentType>().HasIndex(e => e.Name).IsUnique();
        m.Entity<WorkSchedule>().HasIndex(w => w.Name).IsUnique();
        m.Entity<Holiday>().HasIndex(h => h.Date).IsUnique();

        m.Entity<Employee>().HasIndex(e => e.EmployeeCode).IsUnique();
        m.Entity<Employee>().HasIndex(e => e.Email).IsUnique();
        m.Entity<Employee>().HasOne(e => e.Manager).WithMany().HasForeignKey(e => e.ManagerId).OnDelete(DeleteBehavior.Restrict);
        m.Entity<Employee>().HasOne(e => e.User).WithOne(u => u.Employee).HasForeignKey<Employee>(e => e.UserId);
        m.Entity<Employee>().HasOne(e => e.Department).WithMany().HasForeignKey(e => e.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        m.Entity<Employee>().HasOne(e => e.JobRole).WithMany().HasForeignKey(e => e.JobRoleId).OnDelete(DeleteBehavior.Restrict);
        m.Entity<Employee>().HasOne(e => e.EmploymentType).WithMany().HasForeignKey(e => e.EmploymentTypeId).OnDelete(DeleteBehavior.Restrict);
        m.Entity<Employee>().HasOne(e => e.WorkSchedule).WithMany().HasForeignKey(e => e.WorkScheduleId).OnDelete(DeleteBehavior.Restrict);
        m.Entity<Employee>().HasOne(e => e.Team).WithMany().HasForeignKey(e => e.TeamId).OnDelete(DeleteBehavior.SetNull);

        m.Entity<Project>().HasIndex(p => p.Code).IsUnique();
        m.Entity<ProjectTask>().ToTable(t => t.HasCheckConstraint("CK_Task_PlannedHours", "\"PlannedHours\" > 0"));
        m.Entity<ProjectAssignment>().ToTable(t => t.HasCheckConstraint("CK_Assignment_Allocation", "\"AllocationPercent\" BETWEEN 1 AND 100"));
        m.Entity<ProjectAssignment>().HasOne(a => a.Employee).WithMany().HasForeignKey(a => a.EmployeeId).OnDelete(DeleteBehavior.Restrict);

        m.Entity<Timesheet>().HasIndex(t => new { t.EmployeeId, t.WeekStart }).IsUnique();
        m.Entity<Timesheet>().HasOne(t => t.Employee).WithMany().HasForeignKey(t => t.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        m.Entity<TimesheetEntry>().ToTable(t => t.HasCheckConstraint("CK_Entry_Hours", "\"Hours\" > 0 AND \"Hours\" <= 24"));
        m.Entity<TimesheetEntry>().HasOne(e => e.Project).WithMany().HasForeignKey(e => e.ProjectId).OnDelete(DeleteBehavior.Restrict);
        m.Entity<TimesheetApproval>().HasOne(a => a.Manager).WithMany().HasForeignKey(a => a.ManagerId).OnDelete(DeleteBehavior.Restrict);

        m.Entity<Notification>().HasIndex(n => new { n.UserId, n.IsRead });
    }
}

public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__Default");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:Default must be configured.");
        }

        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();

        optionsBuilder.UseNpgsql(connectionString);

        return new AppDbContext(optionsBuilder.Options);
    }
}
