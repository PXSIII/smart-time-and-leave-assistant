using Microsoft.EntityFrameworkCore;
using SmartTime.Api.Data;
using SmartTime.Api.Models;

namespace SmartTime.Api.Services;

/// <summary>Expected-hours calculations (PB-02 schedules and holidays applied to employees).</summary>
public class WorkTimeService
{
    private readonly AppDbContext _db;
    public WorkTimeService(AppDbContext db) => _db = db;

    public static readonly string[] DayCodes = { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" };

    public static string DayCode(DayOfWeek d) => d switch
    {
        DayOfWeek.Monday => "Mon", DayOfWeek.Tuesday => "Tue", DayOfWeek.Wednesday => "Wed",
        DayOfWeek.Thursday => "Thu", DayOfWeek.Friday => "Fri", DayOfWeek.Saturday => "Sat", _ => "Sun"
    };

    public static DateOnly MondayOf(DateOnly date)
    {
        int diff = ((int)date.DayOfWeek + 6) % 7; // Monday = 0
        return date.AddDays(-diff);
    }

    public static List<string> ParseDays(string workingDays) =>
        workingDays.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(d => DayCodes.Contains(d)).Distinct().ToList();

    /// <summary>Hours per day = (end - start) - break. Returns null if the times are invalid.</summary>
    public static decimal? CalculateHoursPerDay(TimeOnly start, TimeOnly end, int breakMinutes)
    {
        if (end <= start || breakMinutes < 0) return null;
        var minutes = (end - start).TotalMinutes - breakMinutes;
        if (minutes <= 0) return null;
        return Math.Round((decimal)minutes / 60m, 2);
    }

    public static void ApplyCalculatedHours(WorkSchedule s)
    {
        var perDay = CalculateHoursPerDay(s.StartTime, s.EndTime, s.BreakMinutes) ?? 0;
        s.HoursPerDay = perDay;
        s.ExpectedWeeklyHours = perDay * ParseDays(s.WorkingDays).Count;
    }

    public record DayExpectation(DateOnly Date, decimal Expected, bool IsHoliday, string? HolidayName, bool IsWorkingDay);

    /// <summary>Expected hours for each day of the week for one employee (0 on holidays, non-working days and outside employment).</summary>
    public async Task<List<DayExpectation>> WeekAsync(Employee employee, DateOnly weekStart)
    {
        var schedule = employee.WorkSchedule ?? await _db.WorkSchedules.FindAsync(employee.WorkScheduleId);
        var weekEnd = weekStart.AddDays(6);
        var holidays = await _db.Holidays.Where(h => h.Date >= weekStart && h.Date <= weekEnd)
            .ToDictionaryAsync(h => h.Date, h => h.Name);
        var days = schedule == null ? new List<string>() : ParseDays(schedule.WorkingDays);

        var result = new List<DayExpectation>();
        for (int i = 0; i < 7; i++)
        {
            var date = weekStart.AddDays(i);
            bool working = days.Contains(DayCode(date.DayOfWeek));
            bool employed = date >= employee.JoinDate && (employee.ExitDate == null || date <= employee.ExitDate);
            holidays.TryGetValue(date, out var holidayName);
            bool isHoliday = holidayName != null;
            decimal expected = (working && employed && !isHoliday && schedule != null) ? schedule.HoursPerDay : 0;
            result.Add(new DayExpectation(date, expected, isHoliday, holidayName, working));
        }
        return result;
    }
}

/// <summary>Holiday import for PB-02. Fixed-date public holidays plus Poya (full moon) days.</summary>
public static class HolidayCalendar
{
    private static readonly string[] PoyaNames =
    {
        "Duruthu", "Navam", "Medin", "Bak", "Vesak", "Poson", "Esala", "Nikini", "Binara", "Vap", "Il", "Unduvap"
    };

    /// <summary>
    /// Poya dates are CALCULATED from the mean lunar cycle (Sri Lanka time) and can differ by a day from the
    /// official calendar. Holidays that move every year (e.g. Thai Pongal, Maha Sivarathri, Ramazan, Deepavali)
    /// are not included. HR should review the imported list and add or correct dates against the official gazette.
    /// </summary>
    public static List<(DateOnly Date, string Name, HolidayType Type)> For(int year)
    {
        var list = new List<(DateOnly, string, HolidayType)>
        {
            (new DateOnly(year, 2, 4), "Independence Day", HolidayType.Public),
            (new DateOnly(year, 4, 13), "Day prior to Sinhala and Tamil New Year", HolidayType.Public),
            (new DateOnly(year, 4, 14), "Sinhala and Tamil New Year", HolidayType.Public),
            (new DateOnly(year, 5, 1), "May Day", HolidayType.Public),
            (new DateOnly(year, 12, 25), "Christmas Day", HolidayType.Public),
        };

        // Mean synodic month from a known new moon (2000-01-06 18:14 UTC); full moon is ~14.77 days later.
        const double synodic = 29.530588853;
        var refNewMoon = new DateTime(2000, 1, 6, 18, 14, 0, DateTimeKind.Utc);
        var start = new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        double k = Math.Floor((start - refNewMoon).TotalDays / synodic) - 1;
        var seenMonths = new HashSet<int>();
        for (int i = 0; i < 16; i++, k++)
        {
            var fullMoonUtc = refNewMoon.AddDays((k * synodic) + 14.765);
            var local = fullMoonUtc.AddHours(5.5); // Sri Lanka time
            if (local.Year != year) continue;
            var name = PoyaNames[local.Month - 1] + " Full Moon Poya Day";
            if (!seenMonths.Add(local.Month)) name = "Adhi " + name;
            list.Add((DateOnly.FromDateTime(local), name, HolidayType.Poya));
        }

        // If a Poya day falls on a fixed public holiday, keep the first entry only (Holiday.Date is unique).
        return list.GroupBy(h => h.Item1).Select(g => g.First()).OrderBy(h => h.Item1).ToList();
    }
}
