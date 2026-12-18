using System.Globalization;

namespace GoalTracker.Services;

public static class GoalMath
{
    /// <summary>
    /// Share of tasks that are done. Dates never affect this number.
    /// </summary>
    public static double TaskProgressPercent(int completed, int total)
    {
        if (total <= 0 || completed <= 0)
            return 0;

        if (completed >= total)
            return 100;

        return completed * 100d / total;
    }

    public static double TimelinePercent(DateOnly today, DateOnly start, DateOnly end)
    {
        if (end <= start || today <= start)
            return 0;

        if (today >= end)
            return 100;

        var totalDays = end.DayNumber - start.DayNumber;
        var elapsedDays = today.DayNumber - start.DayNumber;
        return elapsedDays * 100d / totalDays;
    }

    public static (DateOnly Start, DateOnly End) DefaultRange(DateOnly today)
    {
        var year = today.Month > 7 ? today.Year + 1 : today.Year;
        return (new DateOnly(year, 1, 1), new DateOnly(year, 7, 31));
    }

    public static string ShortMonthDay(DateOnly date) =>
        date.ToString("MMM d", CultureInfo.InvariantCulture);

    public static string RangeYear(DateOnly start, DateOnly end) =>
        start.Year == end.Year
            ? start.Year.ToString(CultureInfo.InvariantCulture)
            : $"{start.Year}–{end.Year}";
}
